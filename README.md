# ConvertSaveXboxSeriesS

Conversor gráfico standalone (`.exe` nativo, zero dependências) para converter saves do **Xbox Series S|X** (exportados via **XBsync**) para o formato de saves do **PC (`larp` / GTA VI)**.

---

## Como usar (Passo a Passo)

### 1. Baixe o executável
Vá na aba [**Releases**](../../releases) e baixe o arquivo **`XboxSaveConverter.exe`** (ou **`XboxSaveConverter.zip`**) da versão mais recente (`0.1.0.alpha`).

### 2. Exporte seu save do Xbox Series S|X
Exporte a pasta do seu save do Xbox (por exemplo, usando o **XBsync**). Ela terá subpastas como:
- `Player`
- `SARC0000`, `SARC0001`, ..., `SARC0015`
- `SettingsProfileSettings`

Cada uma contendo os arquivos `Save Game Data` e `Save Game Header`.

### 3. Execute o `XboxSaveConverter.exe`
1. Clique em **Selecionar...** no campo **1. Pasta do Save do Xbox Series S/X** e escolha a pasta do seu save do Xbox.
   - O programa **detecta automaticamente** todas as subpastas de save (`Player`, `SARC0000`–`SARC0015`, `SettingsProfileSettings`, etc.).
2. Clique em **Selecionar...** no campo **2. Pasta de destino no PC** e selecione obrigatoriamente a pasta **`saves`** do seu Larp:
   - Exemplo: `...\Larp\data\7952987A\saves`
   - *(O programa valida o nome da pasta `saves` para evitar sobrescrever outra pasta por engano.)*
3. Mantenha marcada a opção **Fazer backup automático da pasta saves antes de converter** (um backup `saves.bak-YYYYMMDD-HHMMSS` será criado automaticamente).
4. Clique em **Converter Save para PC**.

### 4. Abra o jogo
Inicie o jogo normalmente (`series-s.cmd` ou `series-x.cmd`). Seus saves do Xbox Series S|X serão carregados direto!

---

## Como funciona por baixo dos panos
- Calcula o hash **FNV-1a 64-bit** de cada container (`{nome}~{hash16}`) exatamente como esperado pelo módulo `xgamesave` do `larp`.
- Gera o arquivo binário `manifest` (strings com prefixo `u32` little-endian) e mapeia `Save Game Data` → `0` e `Save Game Header` → `1` dentro de `v1\`.

---

## Como compilar do zero (Windows)
Não precisa instalar Visual Studio nem SDK externo — usa o `csc.exe` nativo do .NET Framework 4 do Windows:

```cmd
build.cmd
```

O executável será gerado em `dist\XboxSaveConverter.exe`.
