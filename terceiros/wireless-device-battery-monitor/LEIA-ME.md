# Wireless-Device-Battery-Monitor

Drivers de https://github.com/krisgfx9/Wireless-Device-Battery-Monitor, licença GPL-3.0,
commit `c46ba83205b33097d26b7e22fb43f7fad679c5ec`.

Só entraram os arquivos necessários para ler os aparelhos. Mudanças em relação ao original, de dezembro de 2026:

- `src/devices.cpp`: sem a chamada ao HeadsetControl, que abre um programa externo.
- `src/drivers/razer_headset.cpp`: `reportLen` virou `static constexpr`, para compilar no Visual Studio 2019.
