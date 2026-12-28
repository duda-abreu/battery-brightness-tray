# Bateria e Brilho

Dois apps para a barra de tarefas do Windows.

| Bateria | Brilho |
|---|---|
| ![Painel do Bateria](docs/bateria.png) | ![Painel do Brilho](docs/brilho.png) |

**Bateria** mostra a carga do headset e de outros aparelhos sem fio, com tempo restante estimado, gráfico das
últimas 24 horas e aviso de bateria fraca. Também silencia o microfone em todos os programas.

**Brilho** muda o brilho do monitor pelo PC, sem usar os botões dele.

## Instalar

Baixe `Instalar-Bateria-e-Brilho.exe` em Releases e escolha um dos apps ou os dois. Não precisa de administrador.
Funciona no Windows 10 e 11 de 64 bits.

O instalador não tem assinatura digital, então o Windows pode mostrar um aviso na primeira vez.

Os apps abrem junto com o Windows. Para remover, use Configurações > Aplicativos.

## Usar

| | Bateria | Brilho |
|---|---|---|
| Clique no ícone | Abre o painel | Abre o painel |
| Roda do mouse no ícone | Volume do som | Brilho do monitor |
| Teclado | Ctrl+Alt+M silencia o microfone | Ctrl+Alt+PgUp e Ctrl+Alt+PgDn |

As bolinhas no fim do painel trocam a cor de cada app.

## O que funciona

- Headsets Corsair com protocolo Bragi. O app foi testado com o Virtuoso.
- Mouses, teclados, headsets e controles de várias marcas, pelos drivers do
  [Wireless-Device-Battery-Monitor](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor). Depende do modelo,
  e aqui só foram testados em simulação.
- Aparelhos Bluetooth que informam a bateria ao Windows. Os outros aparecem como "não informa".
- Monitores com DDC/CI ligado. Tela de notebook normalmente não tem.

O microfone e o volume são os do headset Corsair, se houver um. Sem ele, são os que o Windows usa por padrão.

Os apps não acessam a internet. As opções e o histórico ficam em `%APPDATA%\Bateria e Brilho`.

## Compilar

Precisa do .NET SDK 8 e do Visual Studio Build Tools com C++.

```powershell
powershell -ExecutionPolicy Bypass -File compilar.ps1
```

O instalador sai em `artefatos`. O código dos apps está em `src`, e o `Leitor` é o programa em C++ que conversa com
os aparelhos de outras marcas.

## Licença

[GPL-3.0](LICENSE), por causa dos drivers do Wireless-Device-Battery-Monitor. As mudanças feitas neles estão em
[terceiros](terceiros/wireless-device-battery-monitor/LEIA-ME.md). A fonte Inter usa a
[SIL Open Font License](src/Comum/fontes/Inter-OFL.txt).
