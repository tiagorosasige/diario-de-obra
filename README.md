# Diário de obra no Venda ERP

Aplicativo que registra o dia a dia da obra, mostra o prédio sendo construído, e roda dentro do Venda ERP. Feito em ASP.NET Razor, C#, Angular, SVG e MongoDB, a partir do modelo oficial de telas customizadas.

**Veja o projeto sendo feito, do código ao app no ar:** https://youtu.be/KaUxD1kII0k

![Corte do prédio](docs/2-corte.png)

## O que ele faz

- **Obras** (`/`): cada obra é um prédio em SVG, com cotas e carimbo. O que foi feito aparece cheio, e o que falta fica só no traço.
- **Corte** (`/obra/{id}`): toque em um andar e arraste o quanto foi feito de cada etapa. Embaixo ficam o calendário do mês e o gráfico do previsto e do feito.
- **Registro do dia** (`/Dia`): clima da manhã e da tarde, equipe, serviços, ocorrências e fotos com marcadores.
- **Folha** (`/Folha`): o dia em A4, com a assinatura do responsável feita com o dedo.
- **Cadastro** (`/Obra`): o prédio aparece enquanto a pessoa digita os andares.

![Obras](docs/1-obras.png)

![Registro do dia](docs/3-dia.png)

![Folha do diário](docs/4-folha.png)

Existe um só registro por obra e por dia. Depois de assinado, o dia não muda mais. O navegador diminui a foto antes de enviar, e o servidor confere o tipo e o tamanho. O cliente vem do ERP, só para leitura, e as datas seguem o horário de Brasília.

## Os pedidos feitos ao Claude

Estão todos em [PROMPTS.md](PROMPTS.md), com data, hora e o texto inteiro.

## Não altere a conexão com o banco

Deixe como estão:

- `App/VendaERP.Core/_Helpers/NAO_ALTERAR_DBSettings.cs`
- a pasta `App/VendaERP.Core/Security/` e o arquivo `App/GlobalData.cs`, que o painel troca sozinho no envio
- as linhas do `App/Program.cs` que registram `DBSettings`, `ConexoesPorLicenca`, `DBAccess` e `LicencaMiddleware`

Dentro do ERP, o aplicativo recebe a conexão da licença de quem abriu, e cada cliente usa a própria base. Se você mudar esses trechos, o aplicativo não grava.

## Ver com dados de exemplo

Não precisa de banco de dados. Instale o SDK do .NET 8 ou mais novo e rode:

```powershell
$env:DADOS_DE_EXEMPLO = '1'
dotnet watch --project App
```

Se você só tem uma versão mais nova do .NET, rode antes `$env:DOTNET_ROLL_FORWARD = 'Major'`.

O Razor abre a página, e o Angular desenha a tela. Para mudar a tela, edite a pasta `front` e gere de novo (precisa do Node.js):

```powershell
cd front
npm install
npm run build
```

O resultado vai para `App/wwwroot/front`.

## Ligar na sua conta de teste

1. Copie `App/appsettings.Local.exemplo.json` para `App/appsettings.Local.json` e preencha com os dados da sua **conta de teste**, que você cria no Painel do Parceiro.
2. Rode sem a variável `DADOS_DE_EXEMPLO`.

O git já ignora o `appsettings.Local.json`. Ele fica só no seu computador: não envie para o GitHub e não inclua no .zip do projeto.

## Testes

Não precisam de banco de dados:

```powershell
dotnet run --project Testes
```

## Onde está cada coisa

| Pasta ou arquivo | Conteúdo |
|---|---|
| `front/src/app` | Telas em Angular: obras, corte, registro do dia, fotos, folha e cadastro |
| `App/Views` | Páginas Razor que abrem o Angular |
| `App/Controllers` | Rotas das obras, dos dias e das fotos |
| `App/Dados` | Regras do diário e gravação no banco |
| `App/VendaERP.Core` | Parte do modelo oficial, não altere |
| `Testes` | Testes das regras |

O primeiro commit é o modelo oficial e o segundo é o diário de obra. A diferença entre os dois mostra tudo o que foi programado.

## Colocar no ar

1. No Painel do Parceiro, abra **Marketplace, Projetos** e crie o projeto. O nome só aceita letras, sem acento.
2. Envie o código em um arquivo `.zip` que leve só a pasta `App`, dentro de uma pasta com o nome do projeto, sem `bin`, `obj` e `appsettings.Local.json`. As outras pastas do repositório ficam de fora: a análise reprova o envio com outro arquivo de projeto além do `App.csproj`.
3. Cadastre o aplicativo, com preço, descrição, imagens e lugar no menu.
4. Aguarde a homologação, que leva até 24 horas.
5. Inclua o aplicativo no plano e marque na licença do cliente.

Quer criar o seu? https://devs.vendaerp.com.br

Todos os dados das imagens são fictícios.
