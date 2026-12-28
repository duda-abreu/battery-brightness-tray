// Lista os aparelhos sem fio conectados e a bateria de cada um.
//
// Cada linha recebida na entrada pede uma leitura. A resposta tem uma linha por aparelho, com campos
// "chave=valor" separados por tabulação, e termina com "FIM". Quando a entrada fecha, o programa sai.
#include <cstdio>
#include <set>
#include <string>
#include <windows.h>

#include "battery_history.h"
#include "devices.h"
#include "report.h"

// Partes do programa original de que os drivers dependem e que aqui não existem.
namespace battery_history {
const std::set<std::wstring>& KeysAtStartup() {
    static const std::set<std::wstring> vazio;
    return vazio;
}
}
namespace device_prefs {
bool G435ReadDuringAudio() { return false; }  // essa leitura interromperia o som
}
namespace report {
std::wstring DumpExtras() { return L""; }
}

namespace {

std::string Utf8(std::wstring texto) {
    for (wchar_t& c : texto)
        if (c < L' ') c = L' ';
    int tamanho = WideCharToMultiByte(CP_UTF8, 0, texto.data(), (int)texto.size(), nullptr, 0, nullptr, nullptr);
    std::string saida(tamanho, '\0');
    WideCharToMultiByte(CP_UTF8, 0, texto.data(), (int)texto.size(), &saida[0], tamanho, nullptr, nullptr);
    return saida;
}

void Imprimir(const DeviceStatus& d) {
    printf("nome=%s\ttipo=%s\tbateria=%d\tnivel=%s\tcarregando=%d\tcheio=%d\tdormindo=%d\tfabricante=%04X\n",
           Utf8(d.name).c_str(), d.kind == DeviceKind::Headset ? "headset" : "outro", d.percent,
           Utf8(d.levelText).c_str(), d.charging, d.full, d.asleep, d.vid);
}

}  // namespace

int main() {
    SetErrorMode(SEM_FAILCRITICALERRORS | SEM_NOGPFAULTERRORBOX);
    CoInitializeEx(nullptr, COINIT_MULTITHREADED);

    char pedido[16];
    while (fgets(pedido, sizeof pedido, stdin)) {
        for (const DeviceStatus& d : PollAllDevices())
            if (d.connected && !d.unsupported) Imprimir(d);
        puts("FIM");
        fflush(stdout);
    }

    ShutdownDevices();
    return 0;
}
