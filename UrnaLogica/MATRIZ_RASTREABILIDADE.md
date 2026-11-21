# Matriz de rastreabilidade — 21/11/2026

Todos os caminhos abaixo são relativos à pasta da solução.

| Requisito / conceito | Código e operação | Como demonstrar |
|---|---|---|
| RF01 · menu | UrnaLogica.WinForms/JanelaPrincipal.cs — ConstruirLayout | Jogar, Resolver, Instruções, Resultados e Sair |
| RF02 · estado e reinício | SessaoAuditoria.ReiniciarMapa; CentralTriagem.Reiniciar; SessaoAuditoria.GerarArquivo; ReiniciarCofre | Reinícios independentes nas abas |
| RF03 · vetor, registros e aleatoriedade | UrnaLogica/Ordenacao.cs — Registro, DadosRegistros.Gerar, ValidarIds | Seed reproduzível, IDs únicos e Fisher-Yates |
| RF04 · três ordenações | UrnaLogica/Ordenacao.cs — Ordenador.Ordenar, Bubble, Merge, Quick | Escolher algoritmo e critério no Arquivo, observar contadores |
| Chave composta | DadosRegistros.Comparar; SessaoAuditoria.OrdenarArquivo | Zona, seção e horário, com preservação do lote |
| RF05 · fila própria | UrnaLogica/Fila.cs — Enfileirar, Desenfileirar, ConsultarInicio, Vazia | Fila da triagem e da BFS, conteúdo registrado após inserção/remoção |
| RF05 · pilha própria | UrnaLogica/Pilha.cs — Empilhar, Desempilhar, ConsultarTopo, Vazia | Reserva e histórico de desfazer |
| RF05 · lista própria | UrnaLogica/ListaLigada.cs — Inserir, Remover, Buscar, Fotografar, Primeiro, Ultimo | Trilha/descarte e retirada da última evidência da trilha para reserva |
| Movimento válido e undo | UrnaLogica/CentralTriagem.cs — Validar, Executar, Desfazer | Recusar E1 antes de E2 e desfazer múltiplas transferências |
| RF06 · grafo | UrnaLogica/Grafo.cs; MapaDasSecoes.Vizinhos | Lista de adjacência, deduplicação de vizinhos, grafo ampliado com 8 vértices/11 arestas |
| Estado e portas | UrnaLogica/MapaDasSecoes.cs — Estado, CompareTo, Mover | Mesmo local com pistas, portas e energias diferentes |
| RF07 · BFS | UrnaLogica/BuscaEmLargura.cs — Resolver, Reconstruir | Ordem FIFO, mínimo de movimentos com custos unitários |
| RF07 · DFS e recursão | UrnaLogica/BuscaEmProfundidade.cs — Resolver, Visitar | Profundidade, caso-base de sucesso e retorno sem solução |
| RF08 · estados visitados | ArvoreAvl<Estado, Estado?> nas duas buscas | Inserção inédita determina expansão, chaves duplicadas são preservadas |
| RF09 · AVL | UrnaLogica/ArvoreAvl.cs — Buscar, Inserir, GirarDireita, GirarEsquerda | Busca por 20 e 99 e rotação de 30,20,10. Testes incluem rotações duplas |
| Árvore de busca | ResultadoBusca.Exploracao; PainelFases.AtualizarArvores | Inspecionar última busca na aba Cofre |
| RF10 · métricas | ResultadoBusca; Experimentos.CompararBuscas; CompararOrdenacoes | Dois cenários e três tamanhos, altura/rotações, tempo médio, visitados/descobertos e pico |
| RF11 · manual e feedback | JanelaPrincipal.TentarMover; PainelFases.ConstruirTriagem, ConstruirArquivo | Jogar com cliques e botões, receber causa de recusas |
| Solver / demo | UrnaLogica/SequenciaDemo.cs; JanelaPrincipal.IniciarDemo, Avancar | BFS/DFS automáticas, pausa, passo, velocidade e interrupção |
| Fase 4 · enigma | SessaoAuditoria.ResolverEnigmaCofre | Responder se as configurações são equivalentes e acompanhar a AVL |
| Fase 5 · integração | SessaoAuditoria.Auditar | Reexecuta o caminho manual, verifica etapas e solução e ordena a saída com Merge Sort |
| Saída dupla | RegistroTecnico; JanelaPrincipal.MostrarRegistro | Resultado funcional e eventos com classe, método, técnica e resultado |
| Exportação de evidências | PainelFases.ExportarEvidencias | JSON com auditoria recalculada, métricas, ambiente e seed |
| RF12 · registro IAG | REGISTRO_IAG.md | Seis interações documentadas, validação humana indicada |
| Testes | UrnaLogica.Verificacoes/Program.cs | Oito grupos de testes, código de saída em falha e relatório JSON |
| Análise técnica | RELATORIO_TECNICO.md; Evidencias_Execucao.json | Teoria, medições locais, convenções e limitações |

Os arquivos de lógica estão no diretório UrnaLogica. O projeto gráfico e o projeto de verificações vinculam esses mesmos arquivos.
Os tipos Estado, Jogada, ResultadoBusca e RegistroTecnico transportam dados. A saída técnica é produzida pelas operações que os criam e consomem.
Os métodos de leitura simples são identificados no código e na matriz, preservando a legibilidade do registro de execução.

A aparência e a interação da janela no Windows e a revisão autoral dos documentos continuam pendentes de conferência humana.
