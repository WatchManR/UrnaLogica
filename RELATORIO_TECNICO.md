# Relatório técnico — Urna Lógica

Versão de trabalho para revisão autoral, 21/11/2026. A implementação e os testes de lógica estão concluídos nesta versão. A execução da janela no Windows e a redação final para entrega em PDF dependem de revisão do autor.

## 1. Objetivo e narrativa

O jogador atua como Analista de Integridade em Verídia, no ano fictício de 2042. Uma falha de sincronização desorganizou os registros e a trilha de processamento. O objetivo é reconstruir uma trilha consistente por meio de regras explícitas.

As cinco etapas são Arquivo Embaralhado, Central de Triagem, Mapa das Seções, Cofre dos Estados e Auditoria Final. As primeiras quatro produzem evidências de conclusão. A auditoria integra essas evidências e concede o quinto selo apenas quando todas são válidas.

O modo manual e o solver utilizam MapaDasSecoes.Mover. O solver explora possibilidades concretas e reconstrói a solução pelos predecessores.

## 2. Regras e condições de vitória

No Arquivo, o jogador escolhe algoritmo e critério. O lote é aceito quando está em ordem crescente por zona, seção e horário e preserva os registros originais.

Na Triagem, a entrada é E1,E2,E3,E4,E5,E6 e a trilha exigida é E2,E4,E1,E6. A fila entrega o primeiro item. A reserva empilha e desempilha pelo topo. Uma evidência só é aceita se for a próxima exigida. E3/E5 podem ser descartadas, e as demais devem ser preservadas. A última evidência da lista pode voltar à reserva. O histórico permite desfazer as operações válidas. A conclusão exige fila e reserva vazias e a lista correta.

E1 a E6 referenciam os primeiros seis registros do lote atual. Gerar ou ordenar novamente o lote reinicia a custódia, pois essas referências podem mudar.

No Mapa, cada movimento custa uma unidade. A Unidade Leste fornece autenticação e o Arquivo Sul fornece sequência. A passagem Norte/Posto exige autenticação. A Unidade Oeste exige sequência. No cenário ampliado, o Centro de Validação e o Cofre exigem ambas as pistas.

No Cofre, duas configurações com o mesmo local e energia, mas pistas/portas diferentes, devem ser reconhecidas como distintas. O exemplo 30,20,10 evidencia uma rotação AVL, e as buscas 20/99 evidenciam sucesso e ausência.

A Auditoria verifica o lote, a custódia, o caminho real, o cofre e a solução verificada por BFS. Também utiliza Merge Sort para ordenar seus resultados.

## 3. Modelagem

Registro contém Id, Zona, Secao, Opcao, Horario e Status. O horário é representado em segundos e formatado apenas na apresentação. Os registros ficam em um vetor. A geração e Fisher-Yates usam Random com seed explícita. A reprodutibilidade é observada com a mesma implementação/runtime.

Estado é um record imutável com posição, autenticação, passagem de autenticação, sequência, passagem Oeste, energia e cenário. A comparação canônica considera todos esses componentes. A igualdade por valor e a comparação para a AVL são coerentes.

Energia integra a chave porque determina as ações futuras. Voltar ao mesmo local com outra pista, porta ou energia cria um estado distinto. O custo estritamente positivo e o orçamento finito limitam o espaço de busca.

Jogada contém validade, próximo estado e mensagem. Uma recusa devolve o estado original.

ResultadoBusca contém rota, ordem de expansão, estados descobertos, pico de fronteira/profundidade, tempo, altura/rotações AVL, retrato da AVL e arestas da árvore de exploração.

RegistroTecnico contém classe, método, técnica e resultado, com retratos opcionais de estado, fila e rotações. Os eventos são opcionais.

## 4. Arquitetura

UrnaLogica contém regras, estruturas e algoritmos, além do protótipo de console. UrnaLogica.WinForms contém apresentação e comandos. UrnaLogica.Verificacoes contém os testes executáveis sem dependência de frameworks externos.

Os projetos gráfico e de verificações vinculam os arquivos originais do núcleo. Assim, a implementação exercitada nos testes é a mesma compilada para a janela.

SessaoAuditoria coordena o lote, a triagem, o estado e o histórico do mapa. As estruturas do núcleo não escrevem diretamente na janela. Observadores opcionais recebem os eventos.

A demonstração calcula a busca, grava os eventos opcionais e depois os reproduz. O mapa distingue o estado explorado do jogador. Na etapa de execução da solução, cada destino é validado pelas mesmas regras do modo manual.

## 5. Estruturas e algoritmos

A fila própria é simplesmente encadeada com início e fim. Inserir no fim e remover do início preservam FIFO. A pilha própria possui topo encadeado e preserva LIFO.

A lista própria é simplesmente ligada, com início, fim e quantidade. Inserção/remoção por posição e busca percorrem os nós. A implementação simplesmente ligada é suficiente porque a interface não precisa percorrer a trilha de trás para frente. A retirada do último item exige localizar seu predecessor.

O desfazer usa uma pilha de fotografias completas das quatro estruturas. Essa escolha simplifica a restauração correta das posições para um enigma pequeno com seis evidências. Ela tem custo linear por fotografia e por restauração.

O grafo usa listas de adjacência. O construtor remove vizinhos repetidos e rejeita arestas apontando para vértices não declarados. Os mapas utilizados são não dirigidos, com adjacências simétricas.

BFS usa a fila própria. Um estado é descoberto quando sua inserção na AVL retorna verdadeiro, e cada estado é expandido no máximo uma vez. Os predecessores armazenados na AVL permitem reconstruir a rota. Com movimentos unitários, o primeiro objetivo retirado da fila tem o menor número de movimentos válidos.

DFS usa recursão. O caso-base de sucesso é atingir o Cofre com as pistas. O retorno sem solução ocorre após esgotar os sucessores válidos ainda não descobertos. O orçamento de energia limita a profundidade. A implementação interrompe ao encontrar a primeira solução.

A AVL própria armazena chave e valor, altura e filhos. A inserção atualiza alturas e aplica rotações simples ou duplas conforme os fatores. Duplicatas preservam o valor e não aumentam a árvore. A remoção AVL não é exigida nem implementada.

Bubble Sort compara vizinhos e encerra quando uma passagem não troca itens. Merge Sort divide recursivamente e intercala, mantendo a ordem relativa de chaves iguais. Quick Sort usa pivô central e partição com dois índices. Cada algoritmo aceita o mesmo comparador.

## 6. Complexidade

| Operação | Tempo esperado sem coleta técnica | Espaço relevante |
|---|---|---|
| Fila inserir/remover e pilha push/pop | O(1) | O(n) para os nós |
| Lista buscar ou acessar posição | O(n) | O(n) para os nós |
| Lista inserir/remover no início | O(1) | Um nó ou sua remoção |
| Lista inserir/remover no meio/fim nesta implementação | O(n) | Um nó ou sua remoção |
| Desfazer por fotografia | O(n) para capturar/restaurar | O(n) por ação guardada |
| AVL buscar/inserir | O(log S) | O(S), com recursão O(log S) |
| Bubble Sort | O(n²), melhor caso O(n) | O(1) auxiliar no algoritmo |
| Merge Sort | O(n log n) | O(n) auxiliar |
| Quick Sort | Média O(n log n), pior O(n²) | Recursão média O(log n), pior O(n) |
| BFS/DFS com controle em AVL | O((S + T) log S) | O(S + T) incluindo exploração registrada |

S é o número de estados alcançáveis e T o número de transições examinadas. O espaço de estados pode ser muito maior que o mapa físico, pois pistas, portas e energia multiplicam configurações.

O invólucro de ordenação sempre copia a entrada, acrescentando O(n) de espaço para todos os algoritmos. Essa cópia inicial fica fora do cronômetro.

Na comparação de registros, cada chamada ao comparador conta uma comparação. Movimentos contam escritas no vetor/auxiliar, e uma troca conta três transferências incluindo a temporária. Leitura de pivô, inicialização e cópia inicial não entram nessa contagem.

A fotografia da fila é O(n). Fotografias de subárvores em rotações também têm custo proporcional ao retrato. A instrumentação pode alterar fortemente tempo e memória. Os experimentos de comparação a desativam.

O cronômetro da busca inclui a descoberta, a exploração, a reconstrução da rota e a coleta técnica quando ativada. A construção do retrato final da AVL, a reprodução, os desenhos e as pausas ficam fora do intervalo medido.

## 7. Testes

O projeto UrnaLogica.Verificacoes executa famílias de casos em oito grupos. Inclui vetores vazios, unitários, ordenados, inversos, repetidos, chaves compostas e preservação da entrada.

Fila, pilha e lista têm casos vazios, reutilização, múltiplas operações e consultas. AVL tem buscas existentes/ausentes, duplicatas, quatro tipos de rotação e invariantes independentes de altura, ordem e balanceamento após 500 inserções.

A triagem verifica conservação das evidências, recusas sem alteração, remoção da trilha, undo e reinício. O grafo testa vértice isolado, duplicação de vizinhos e referência inválida.

BFS é confrontada com um oráculo independente usando Queue e HashSet da biblioteca padrão exclusivamente no projeto de testes. Os dois cenários são exercitados com energia de zero a treze. Verificam-se mínimo de movimentos, ausência de solução, ausência de expansões repetidas, caminho válido e árvore de exploração.

A integração joga uma sessão completa, verifica a auditoria, invalida a custódia após reordenar e confirma a invalidação de um resultado anterior após undo.

Foram aprovadas **3763 verificações**, contadas como asserções dentro dessas famílias de testes. A contagem é registrada no JSON de execução.

A aplicação Windows Forms foi compilada por direcionamento de plataforma em Linux. A interação visual precisa ser conferida no Windows, inclusive cliques, menus, rolagem, pausa, reinício e exportação.

## 8. Resultados experimentais

Ambiente medido: Debian GNU/Linux 13 (trixie); .NET 8.0.34; X64; configuração=Release; processadores lógicos=9; repetições=3; coleta técnica desligada; aquecimento anterior às medições; tempo médio em ms.

A seed dos experimentos de ordenação foi 2042. Houve aquecimento e três repetições por combinação. Os tempos são médias em milissegundos no mesmo ambiente. Medidas submilissegundo são sensíveis a resolução, JIT, agendamento e ruído.

| Cenário | Estratégia | Movimentos | Expandidos | Descobertos | Pico | Altura AVL | Rotações |
|---|---|---|---|---|---|---|---|
| Prototipo | BFS | 5 | 13 | 13 | 4 | 4 | 6 |
| Prototipo | DFS | 5 | 13 | 13 | 6 | 4 | 8 |
| Ampliado | BFS | 6 | 66 | 81 | 23 | 7 | 52 |
| Ampliado | DFS | 12 | 58 | 58 | 13 | 7 | 39 |

Pico representa elementos na fila para BFS e profundidade de chamadas para DFS. São medidas de fronteira diferentes. No cenário ampliado, a BFS encontrou uma solução de seis movimentos e a DFS encontrou uma de doze. Esse resultado decorre do mapa, do orçamento e da ordem dos vizinhos desta instância. Não é uma propriedade universal dos tempos de execução.

| n | Algoritmo | Comparações | Movimentos | Média ms |
|---|---|---|---|---|
| 20 | BubbleSort | 184 | 300 | 0.0155 |
| 20 | MergeSort | 63 | 176 | 0.0065 |
| 20 | QuickSort | 119 | 66 | 0.0169 |
| 100 | BubbleSort | 4922 | 7581 | 0.9717 |
| 100 | MergeSort | 552 | 1344 | 0.0420 |
| 100 | QuickSort | 830 | 456 | 0.0501 |
| 500 | BubbleSort | 124315 | 193581 | 5.1220 |
| 500 | MergeSort | 3846 | 8976 | 0.3247 |
| 500 | QuickSort | 5980 | 3228 | 0.3424 |

Bubble Sort exige mais comparações nessa geração conforme n aumenta. Merge Sort e Quick Sort apresentam contagens menores nessas instâncias. Essas medições não demonstram ausência de casos ruins para Quick Sort.

As médias completas das buscas estão em Evidencias_Execucao.json. A interface permite repetir as medições no computador da apresentação. Tempos entre máquinas e condições diferentes devem ser identificados e discutidos separadamente.

## 9. Uso de IAG

REGISTRO_IAG.md contém seis interações com objetivos, contribuições e validações. A geração de código e a execução dos testes pelo assistente não substituem a compreensão e a curadoria pelo autor.

As primeiras versões tiveram testes manuais relatados pelo autor. A versão atual ainda requer validação humana do código e da interface, preenchimento das alterações próprias e adequação da declaração à orientação da professora.

## 10. Decisões, limitações e próximos ajustes

Foi escolhida uma aplicação local em Windows Forms por compatibilidade com o ambiente de apresentação do autor. O núcleo é independente de controles gráficos e o protótipo console continua disponível.

A demo automática cobre a fase do mapa. As demais etapas são jogadas manualmente. A decisão acompanha a orientação de que a demonstração não precisa percorrer todo o jogo.

Os mapas são fixos e não há editor nem geração procedural. A partida fica em memória. Fechar a janela encerra a sessão. O arquivo JSON exporta evidências e métricas, e não é um mecanismo de restaurar partida.

O histórico de undo e os eventos armazenados favorecem a clareza para instâncias pequenas. Uma versão maior poderia usar comandos inversos e limitar a retenção de fotografias. A interface mantém até dois mil registros técnicos visíveis. A árvore e os resultados da busca são armazenados separadamente.

A API de inicialização de mapas aceita energia de zero a cinquenta para manter o recorte de exploração pequeno. Os cenários utilizados na interface usam cinco e doze. Não foram avaliadas instâncias grandes.

Antes da entrega, o autor deve revisar as conclusões e os documentos, executar a janela no Windows e produzir a versão final do relatório em PDF. O código, as medições e a matriz fornecem as evidências para essa revisão.
