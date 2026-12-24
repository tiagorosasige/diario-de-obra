# Diário de obra

App para construtora e engenheiro: diário de obra com clima, equipe, serviços e fotos de cada dia.

- `App/`: modelo de telas do Venda ERP (ASP.NET Core, .NET 8, MongoDB).
- `front/`: app em Angular.

## Regras

### Escopo
- Trabalhe só nesta pasta (`diario-de-obra`).
- Não altere nada em `App/VendaERP.Core/` (inclui `Security/`) nem o arquivo `App/GlobalData.cs`.
- Em `App/Program.cs`, não altere as linhas de `DBSettings`, `ConexoesPorLicenca`, `DBAccess` e `LicencaMiddleware`.
- Não abra `appsettings.Local.json`, nem o inclua em buscas de conteúdo.

### Execução
- O app já roda com `dotnet watch` na porta 5210. Não inicie outro.
- Não abra navegador. A página já fica aberta ao lado.

- O Razor abre a página (`Views/Dashboard/Index.cshtml`) e o Angular cuida da tela.
- Depois de mudar o `front`, rode `npm run build` nele. A saída vai para `App/wwwroot/front`, com nomes fixos; não edite esses arquivos à mão.

### Identidade visual
- Projeto de engenharia: fundo branco, traço fino azul-escuro, cotas e carimbo de prancha.
- Amarelo de capacete só para destacar. Sem degradê.
- Fonte Inter, de `front/public/fontes`.

### Testes
- Não faça testes de arquivos (envio de fotos) soltos pelo terminal: eles ficam no projeto `Testes`.
- `Testes/` não usa banco nem pacotes. Servidor: `dotnet build Testes -o <pasta temporária>` e `dotnet <pasta temporária>/Testes.dll` (a pasta separada evita mexer no app que está rodando). Contas da tela: `node --test Testes/tela.test.mjs`.

### Edição e dependências
- Altere arquivos pela edição normal, sem script no terminal.
- Não instale pacotes nem baixe programas.

### Dados
- Em desenvolvimento, com `DADOS_DE_EXEMPLO=1`, os dados ficam só na memória.
- Fora disso, tudo vai para o banco do ERP pelo `DBAccess`, em coleções próprias (`DiarioObra*`), com os arquivos das fotos em coleção separada.
- O cliente vem do cadastro do ERP, só para leitura.
- Um registro por obra e por dia (`_id` = "obra:data"). Dia assinado nunca muda: toda escrita no dia exige que não haja assinatura.
- Datas e horas sempre no horário de Brasília.
