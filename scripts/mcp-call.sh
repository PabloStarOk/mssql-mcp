#!/usr/bin/env bash
# Llama al servidor MCP publicado por stdio, sin necesitar un cliente MCP.
# Hace el saludo del protocolo (initialize + notifications/initialized), envía UNA petición, imprime la respuesta
# (una línea JSON) y cierra el servidor.
#
# Uso:
#   scripts/mcp-call.sh [opciones] list                       # tools/list
#   scripts/mcp-call.sh [opciones] call <herramienta> [json]  # tools/call con los argumentos en JSON
#   scripts/mcp-call.sh [opciones] raw <método> [json]        # cualquier método (por ejemplo ping)
#
# Opciones:
#   -b <ruta>   binario del servidor (también MCP_BINARY)
#   -t <seg>    espera máxima por respuesta, 30 por defecto (también MCP_TIMEOUT)
#   -l          muestra el log JSON del servidor (stderr) aunque todo vaya bien
#   -h          esta ayuda
#
# La configuración llega por el entorno, igual que desde un cliente MCP:
#   MssqlMcp__ConnectionString='Server=...;Database=...;User Id=...;Password=...' scripts/mcp-call.sh list
#
# Código de salida: 0 respuesta correcta; 1 error del script o del servidor al arrancar; 2 respuesta con error
# (error JSON-RPC o resultado con isError).

set -euo pipefail

readonly PROTOCOL_VERSION="2025-06-18"

script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo_root="$(cd "${script_dir}/.." && pwd)"
binary="${MCP_BINARY:-${repo_root}/src/MssqlMcp/bin/Release/net11.0/linux-x64/publish/mssql-mcp}"
timeout_seconds="${MCP_TIMEOUT:-30}"
show_log=0
log_file=""
server_pid=""

die() {
    printf 'mcp-call: %s\n' "$1" >&2
    exit 1
}

usage() {
    sed -n '2,/^$/p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'
}

# Detiene el servidor y espera a que termine de verdad: SIGTERM y, si a los 5 s sigue vivo, SIGKILL.
# Así, al volver el script no queda ningún proceso ni conexión a medio cerrar.
cleanup() {
    if [[ -n "${server_pid}" ]] && kill -0 "${server_pid}" 2>/dev/null; then
        kill "${server_pid}" 2>/dev/null || true

        for _ in $(seq 1 50); do
            kill -0 "${server_pid}" 2>/dev/null || break
            sleep 0.1
        done

        kill -9 "${server_pid}" 2>/dev/null || true
    fi

    if [[ -n "${log_file}" ]]; then
        rm -f "${log_file}"
    fi
}

# Envía una línea JSON al servidor.
send() {
    printf '%s\n' "$1" >&"${MCP[1]}"
}

# Lee líneas del servidor hasta encontrar la respuesta con el id pedido; la deja en $response.
# Falla si el servidor termina o si pasa el tiempo máximo sin respuesta.
wait_for_response() {
    local id="$1"
    local line

    response=""
    while IFS= read -r -t "${timeout_seconds}" line <&"${MCP[0]}"; do
        if [[ "${line}" == *"\"id\":${id},"* || "${line}" == *"\"id\":${id}}"* ]]; then
            response="${line}"
            return 0
        fi
    done

    return 1
}

fail_with_log() {
    printf 'mcp-call: %s\n' "$1" >&2
    if [[ -s "${log_file}" ]]; then
        printf '%s\n' '--- log del servidor (stderr) ---' >&2
        cat "${log_file}" >&2
    fi

    exit 1
}

while getopts ':b:t:lh' option; do
    case "${option}" in
        b) binary="${OPTARG}" ;;
        t) timeout_seconds="${OPTARG}" ;;
        l) show_log=1 ;;
        h) usage; exit 0 ;;
        :) die "la opción -${OPTARG} necesita un valor" ;;
        *) die "opción desconocida -${OPTARG} (usa -h)" ;;
    esac
done
shift $((OPTIND - 1))

[[ $# -ge 1 ]] || { usage >&2; exit 1; }
[[ "${timeout_seconds}" =~ ^[0-9]+$ && "${timeout_seconds}" -gt 0 ]] || die "-t debe ser un número de segundos mayor que cero"

command_name="$1"
shift

case "${command_name}" in
    list)
        method="tools/list"
        params='{}'
        ;;
    call)
        [[ $# -ge 1 ]] || die "call necesita el nombre de la herramienta"
        tool="$1"
        arguments="${2:-}"
        [[ -n "${arguments}" ]] || arguments='{}'
        [[ "${tool}" =~ ^[A-Za-z0-9_.-]+$ ]] || die "el nombre de la herramienta solo admite letras, números, _, . y -"
        method="tools/call"
        params="{\"name\":\"${tool}\",\"arguments\":${arguments}}"
        ;;
    raw)
        [[ $# -ge 1 ]] || die "raw necesita el nombre del método"
        method="$1"
        params="${2:-}"
        [[ -n "${params}" ]] || params='{}'
        [[ "${method}" =~ ^[A-Za-z0-9_./-]+$ ]] || die "el nombre del método no es válido"
        ;;
    *)
        die "comando desconocido '${command_name}' (usa list, call o raw)"
        ;;
esac

[[ -x "${binary}" ]] || die "no se encuentra el binario ejecutable: ${binary}
Publícalo con: dotnet publish src/MssqlMcp/MssqlMcp.csproj -c Release -r linux-x64   (o indica otro con -b / MCP_BINARY)"

log_file="$(mktemp)"
# Ctrl+C o una señal de terminación también deben detener al servidor: salir con 130/143 ejecuta el trap de EXIT.
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

# El servidor hereda el entorno de este script (ahí va MssqlMcp__ConnectionString). Su log JSON va a un archivo aparte.
coproc MCP { exec "${binary}" 2>"${log_file}"; }
server_pid="${MCP_PID}"

initialize="{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"${PROTOCOL_VERSION}\",\"capabilities\":{},\"clientInfo\":{\"name\":\"mcp-call.sh\",\"version\":\"1.0.0\"}}}"
send "${initialize}" 2>/dev/null || fail_with_log "el servidor terminó antes de recibir el saludo"

wait_for_response 1 || fail_with_log "el servidor no respondió a initialize (terminó o superó ${timeout_seconds} s)"

send '{"jsonrpc":"2.0","method":"notifications/initialized"}'
send "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"${method}\",\"params\":${params}}"

wait_for_response 2 || fail_with_log "el servidor no respondió a ${method} (terminó o superó ${timeout_seconds} s)"

printf '%s\n' "${response}"

# Cerrar stdin es la forma normal de pedirle al servidor que termine; si no lo hace en 5 s, cleanup lo detiene.
eval "exec ${MCP[1]}>&-"
for _ in $(seq 1 50); do
    kill -0 "${server_pid}" 2>/dev/null || break
    sleep 0.1
done

if [[ "${show_log}" -eq 1 && -s "${log_file}" ]]; then
    printf '%s\n' '--- log del servidor (stderr) ---' >&2
    cat "${log_file}" >&2
fi

if [[ "${response}" == *'"error":'* || "${response}" == *'"isError":true'* ]]; then
    exit 2
fi
