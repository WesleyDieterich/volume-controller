# Controle de Volume (VolumeController)

Aplicativo leve para Windows desenvolvido em C# que impede o volume principal do Windows de ultrapassar um limite máximo configurado, exigindo senha para liberação temporária.

## Recursos

- **Limite máximo de volume configurável** (`0%` a `100%`) monitorado em tempo real via API nativa **Windows Core Audio** (COM Interop, sem dependências externas).
- **Proteção por senha**: ao tentar ultrapassar o limite, o volume é imediatamente limitado e uma senha é solicitada (senha padrão inicial: `1234`, configurável na interface e salva com hash SHA-256 + salt).
- **Tempo de liberação configurável**: após digitar a senha correta, o volume fica liberado por 5 minutos por padrão (ajustável de `1` a `1440` minutos) e volta a bloquear automaticamente ao final do tempo.
- **Execução em segundo plano sem bandeja**: ao fechar a janela (`X`), o programa permanece ativo em segundo plano sem aparecer na bandeja do sistema. Para reabrir, execute o programa novamente ou pressione `Ctrl + Alt + Shift + V`.
- **Iniciar com o Windows**: suporte ao argumento `--background` e opção tanto no instalador quanto na própria interface.
- **Compatibilidade nativa**: compilado para **.NET Framework 4.x** (nativo no Windows 10 e Windows 11, sem precisar instalar runtimes adicionais).

## Instalação rápida (Windows 10/11)

1. Baixe a pasta `Release/` (ou o pacote `Release/VolumeController-1.0.0-Windows.zip`).
2. Execute `Instalar-VolumeController.exe`.
3. Escolha a pasta de instalação e as opções desejadas (como **Iniciar automaticamente com o Windows**).

Você também pode usar `Release/app/VolumeController.exe` de forma portátil (arquivo único).

## Como compilar a partir do código-fonte

No PowerShell (Windows 10/11):

```powershell
powershell -ExecutionPolicy Bypass -File .\build-release.ps1
```

Isso gera em `Release/`:
- `Release/app/VolumeController.exe` — executável standalone do programa
- `Release/Instalar-VolumeController.exe` — assistente de instalação/desinstalação
- `Release/VolumeController-1.0.0-Windows.zip` — pacote pronto para distribuição
