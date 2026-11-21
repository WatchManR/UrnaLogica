# Urna Lógica — cinco etapas integradas

Jogo acadêmico em C# sobre auditoria de uma eleição inteiramente fictícia em Verídia, em 2042.

## Executar no Visual Studio

1. Extraia o ZIP em uma pasta nova, preservando a versão anterior se tiver anotações locais.
2. Abra UrnaLogica.sln.
3. Defina UrnaLogica.WinForms como Projeto de Inicialização.
4. Execute com F5. O projeto usa .NET 8 e Windows Forms. A instalação do Visual Studio precisa incluir desenvolvimento para desktop com .NET e o SDK .NET 8.

A solução também contém o protótipo console e o projeto UrnaLogica.Verificacoes. O menu apresenta Jogar, Resolver, Instruções, Resultados e Sair.

## Partida de conferência

### 1. Arquivo

O lote padrão contém 30 registros, gerados e embaralhados com seed 2042.
Selecione BubbleSort, MergeSort ou QuickSort e o critério ZonaSecaoHorario. Clique em Ordenar.
O selo exige a ordem zona, seção e horário, e a preservação dos registros originais.
Você também pode experimentar Horario e Identificador. Cada ordenação reinicia a triagem porque as referências E1–E6 correspondem aos seis primeiros IDs do lote atual.

### 2. Triagem

Objetivo E2 → E4 → E1 → E6. A fila usa FIFO, a reserva usa LIFO e a trilha é uma lista simplesmente ligada.
Use esta sequência de referência para conferir as regras:

1. Fila → Reserva. Guarda E1.
2. Fila → Trilha. Aceita E2.
3. Fila → Descarte. Descarta E3.
4. Fila → Trilha. Aceita E4.
5. Reserva → Trilha. Aceita E1.
6. Fila → Descarte. Descarta E5.
7. Fila → Trilha. Aceita E6.

A sequência acima é um roteiro humano de teste. O jogo valida cada transferência pelas estruturas e pelo próximo item exigido.
Trilha → Reserva remove a última evidência da lista e a empilha. Essa ação também pode ser desfeita.
Desfazer restaura todas as posições na fila, reserva, trilha e descarte. Um descarte de evidência obrigatória deve ser recusado.

### 3. Mapa

O cenário padrão Ampliado tem oito vértices, onze conexões e doze unidades de energia.
Cada movimento consome uma unidade. Unidade Leste fornece autenticação e Arquivo Sul fornece sequência.
Unidade Oeste exige sequência. Centro de Validação e Cofre exigem ambas as pistas.
Uma rota manual válida é Central → Arquivo Norte → Unidade Leste → Arquivo Sul → Unidade Oeste → Centro de Validação → Cofre.

Você pode clicar no mapa ou escolher um vizinho e usar Mover.
O cenário Prototipo preserva os cinco locais e cinco unidades de energia da primeira versão.

A demo permite escolher BFS ou DFS, velocidade, pausa e passo a passo.
Com exploração técnica ativada, reproduz os eventos registrados da busca e depois executa a rota.
Durante a exploração gravada, o mapa mostra o estado expandido. O painel PARTIDA mostra o jogador.
Encerrar durante a exploração preserva o jogador. Encerrar durante a solução preserva os movimentos executados.
Reiniciar mapa ou mudar o cenário cancela a demo e restaura o cenário selecionado.

BFS e DFS usam a AVL própria para descobrir estados e registrar predecessores.
A chave inclui posição, autenticação, sequência, portas, energia e cenário.
O limite de energia limita a recursão da DFS. Os cenários da interface usam 5 e 12 unidades.

### 4. Cofre

Compare os estados apresentados e escolha São distintos.
O jogo insere 30, 20 e 10 na AVL e demonstra a rotação à direita.
Também verifica a busca por 20, existente, e por 99, ausente.
As abas mostram antes/depois da rotação, AVL final e árvore de exploração da última busca.
Selecione uma rotação no painel técnico para rever seu antes/depois.

### 5. Auditoria

Auditar partida confere o lote, a triagem, a rota realmente executada e o exercício do cofre.
O histórico do mapa é reexecutado pelas regras, e a BFS verifica uma solução a partir do estado inicial do cenário.
Os resultados da auditoria são ordenados pelo Merge Sort.
A etapa final só é aprovada quando as cinco verificações são verdadeiras.

Comparar algoritmos executa BFS/DFS nos dois cenários e as três ordenações com tamanhos 20, 100 e 500, usando três repetições e aquecimento.
Exportar evidências grava um JSON com a auditoria recalculada, medições, seed e ambiente de execução.
Execute as medições no computador da apresentação para obter os dados do seu ambiente.

## Saída técnica

O painel comum às cinco etapas mostra classe/método, conceito e resultado concreto.
Os eventos são opcionais e o retorno funcional continua tipado.
Na demo, pausas e desenhos são executados depois do cálculo da busca. O tempo inclui a coleta técnica quando ativada.
O modo Sem pausa usa um temporizador com intervalo de 1 ms, cuja frequência real depende do Windows.
Fotografias da fila e das rotações acrescentam custo à instrumentação. Para comparar desempenho, use a comparação própria, sem coleta técnica.

## Verificar por linha de comando

Na pasta da solução:

```bash
dotnet build UrnaLogica.sln -c Release
dotnet run -c Release --project UrnaLogica.Verificacoes -- Evidencias_Execucao.json
```

O executável de verificações retorna código de saída 1 se detectar uma falha.
A versão deste pacote compilou em Release, com zero erros e zero avisos, e passou 3763 verificações em oito grupos.
As medições reais estão em Evidencias_Execucao.json. As contagens refletem casos e asserções dos grupos, incluindo famílias de entradas repetidas.

## Documentação e pendências da revisão

UrnaLogica/MATRIZ_RASTREABILIDADE.md localiza os requisitos no código.
RELATORIO_TECNICO.md registra modelagem, regras, algoritmos, complexidade, testes e limitações.
REGISTRO_IAG.md documenta seis interações relevantes e identifica a validação humana ainda pendente.
O relatório técnico está em formato editável para revisão antes de sua versão final em PDF.

A interface foi compilada em Linux com direcionamento para Windows. Aparência, cliques, seleção de abas, exportação e controles do temporizador ainda precisam de conferência no seu Windows.
O jogo permanece sem persistência de partidas. Fechar a janela encerra a sessão.
