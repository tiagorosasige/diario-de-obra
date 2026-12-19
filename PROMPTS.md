# Pedidos feitos ao Claude

Cada pedido digitado no VS Code para criar este projeto, na ordem, com a data e a hora do envio e o texto inteiro.

## Pedido 1, 19/12/2026 às 12:49:19

Leia a pasta diario-de-obra. Ela tem o modelo de telas do Venda ERP e, em front, um Angular novo. Vamos fazer um app para construtora e engenheiro: o diário de obra, com clima, equipe, serviços e fotos de cada dia. Me explique em poucas linhas como você faria. Ainda não programe.

## Pedido 2, 19/12/2026 às 12:50:27

Crie um CLAUDE.md com as regras. Trabalhe só nesta pasta. Não altere a pasta VendaERP.Core, nem as linhas DBSettings e DBAccess do Program.cs. Não abra o appsettings.json. O app já roda com dotnet watch na porta 5210, então não inicie outro. Não abra navegador, a página já fica aberta aqui ao lado. Mude os arquivos pela edição normal, sem script no terminal. Não instale pacotes nem baixe programas. Com DADOS_DE_EXEMPLO=1, em desenvolvimento, os dados ficam só na memória.

## Pedido 3, 19/12/2026 às 12:51:13

Agora ligue o Angular ao Razor. O Razor abre a página, e o Angular cuida da tela. O build do Angular vai para App/wwwroot/front, com nomes fixos. Comece só com o título, Diário de Obra, abrindo direto no início. Troque a barra cinza do modelo por um topo leve, e tire os exemplos do menu.

## Pedido 4, 19/12/2026 às 12:54:03

Quero uma identidade própria, de projeto de engenharia. Fundo branco, traço fino azul-escuro, cotas e carimbo de prancha, e amarelo de capacete só para destacar. Sem degradê. Use a fonte Inter, que já está em front/public/fontes. Na tela inicial, cada obra é um prédio desenhado em SVG, visto em corte, com o número de andares dela. O que já foi feito aparece preenchido, e o que falta aparece só no traço. Crie quatro obras de exemplo bem diferentes, e aproveite a largura da tela no computador.

## Pedido 5, 19/12/2026 às 12:56:38

Ao tocar em uma obra, abre o corte do prédio em tamanho grande, com fundação, andares e cobertura. Toque em um andar para ver as etapas dele: estrutura, alvenaria, instalações e acabamento, com o quanto já foi feito de cada uma. Arraste para mudar o quanto foi feito, e o desenho muda junto. Precisa funcionar também pelo teclado.

## Pedido 6, 19/12/2026 às 13:00:42

Crie o registro do dia, em /Dia. Clima da manhã e da tarde, com sol, nuvem ou chuva desenhados em SVG. Equipe, com mais e menos para cada função. Serviços feitos, escolhendo o andar e a etapa. E um campo de ocorrências. Se choveu o dia todo, ofereça marcar como dia parado.

## Pedido 7, 19/12/2026 às 13:03:04

Agora as fotos do dia. A pessoa escolhe ou tira a foto pelo celular, e o navegador diminui a imagem antes de enviar. Ela toca na foto para colocar um marcador numerado, e escreve o que é cada um. Valide o tipo e o tamanho também no servidor. Nos exemplos, desenhe as fotos em SVG, sem usar imagem da internet.

## Pedido 8, 19/12/2026 às 13:08:18

Não faça esse teste de arquivos no terminal, ele fica para o projeto de testes, no final. Só compile. No registro do dia, deixe sol, nuvem e chuva na mesma linha. Na tela da obra, mostre o calendário do mês: cada dia com o desenho do clima, se teve registro e se a obra parou. Embaixo, um gráfico em SVG com o previsto e o feito, semana a semana, e a diferença escrita em dias.

## Pedido 9, 19/12/2026 às 13:10:55

Crie a folha do diário, em /Folha, para imprimir em A4: os dados da obra no carimbo da prancha, clima, equipe, serviços, ocorrências e as fotos com os marcadores. No fim, espaço para a assinatura do responsável, feita com o dedo na tela. Depois de assinado, o dia não muda mais.

## Pedido 10, 19/12/2026 às 13:13:06

Falta cadastrar a obra, em /Obra. Nome, endereço, cliente, quantos andares, data de início e de entrega. O prédio vai sendo desenhado enquanto a pessoa digita. Permita editar, mas nunca tirar um andar que já tem serviço registrado.

## Pedido 11, 19/12/2026 às 13:15:53

Grave tudo no banco do ERP, em coleções próprias, usando o DBAccess, com as fotos em uma coleção separada. O cliente vem do cadastro do ERP, só para leitura. Só existe um registro por obra e por dia, mesmo com dois celulares salvando juntos, e o dia assinado nunca muda. Use sempre o horário de Brasília.

## Pedido 12, 19/12/2026 às 14:55:46

Por último, crie um projeto Testes, sem banco de dados. Teste dois registros no mesmo dia, mudança em dia assinado, o cálculo do avanço da obra, a diferença em dias, foto grande demais e arquivo que não é imagem. Compile tudo e me diga o resultado.

## Pedido 13, 19/12/2026 às 14:58:52

Pode corrigir: obra com 100% mostra Concluída, sem contar atraso. Também vi as telas, e dá para melhorar. Tire a faixa cinza de trás dos títulos, e troque o menu vazio do topo por uma barra azul de prancha, com Obras, Registrar o dia e Cadastrar obra. No registro do dia, o clima e a equipe vêm primeiro, e as fotos depois. Em /Folha sem escolher nada, abra o último dia registrado. No cadastro, já mostre um prédio de exemplo em traço claro, até a pessoa digitar os andares.
