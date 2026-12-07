# BitBuddy

BitBuddy é um projeto de bichinho virtual em formato de widget: pequeno o bastante para acompanhar o dia a dia na área de trabalho, mas contínuo o bastante para que o mundo do bichinho siga avançando mesmo quando o widget está fechado ou o computador está desligado.

Este README registra a visão inicial, os sistemas desejados e uma proposta de etapas. As decisões ainda em aberto estão identificadas como tal; elas devem ser resolvidas antes de virarem regras rígidas ou escolhas técnicas.

## Visão do projeto

Criar uma experiência acolhedora de cuidado e companhia, inspirada nos bichinhos virtuais clássicos, com:

- necessidades que evoluem ao longo do tempo real;
- espécies, personalidades e evoluções que deem identidade a cada bichinho;
- interações rápidas adequadas a um widget;
- uma ferramenta de desenvolvimento para desenhar e cadastrar os personagens e suas evoluções;
- espaço para adicionar novos conteúdos sem precisar reconstruir os sistemas centrais.

O projeto deve ser simples de entender, mas oferecer motivos para voltar: cuidar, brincar, observar o crescimento, colecionar conquistas e personalizar a experiência.

## Princípios de design

1. **O tempo do jogo é o tempo real.** As necessidades avançam durante o uso e também durante períodos offline.
2. **O widget facilita interações rápidas.** A experiência completa pode ter telas auxiliares, mas os cuidados mais frequentes devem ficar a um clique, sem navegar por muitos menus.
3. **Espécies diferentes podem ter necessidades diferentes.** Mamíferos, insetos, aves, répteis, aquáticos, alienígenas, dragões e robôs são categorias iniciais, não uma lista fechada.
4. **Conteúdo deve ser expansível.** Personagens, alimentos, evoluções, jogos, temas e itens visuais devem poder ser adicionados sem duplicar regras.
5. **A apresentação visual deve ser legível em tamanho pequeno.** A arte pode ser pixelada sem ficar excessivamente limitada ou difícil de reconhecer.
6. **As regras precisam ser compreensíveis e justas.** O jogador deve conseguir perceber o que o bichinho precisa e por que seu estado mudou.
7. **Acessibilidade faz parte da interface.** Não depender somente de cores para comunicar estados; combinar indicadores com ícones, expressões ou texto curto.

## Ciclo principal

1. Verificar como o bichinho está e quais necessidades estão mais urgentes.
2. Cuidar dele com ações rápidas: alimentar, oferecer água, limpar, dar banho, escovar os dentes, colocá-lo para dormir ou brincar.
3. Acompanhar mudanças de humor, saúde, crescimento e evolução.
4. Desbloquear conquistas e personalizar o widget.
5. Voltar mais tarde e encontrar o bichinho atualizado de acordo com o tempo real transcorrido.

O widget deve destacar as necessidades mais urgentes e oferecer acesso direto às ações frequentes. Indicadores devem combinar texto curto, ícones ou expressões com cor, para não depender somente da percepção de cores.

O ciclo de coleção proposto é: escolher uma categoria de ovo → incubar e chocar → cuidar e treinar → evoluir → registrar novas descobertas na galeria.

### Composição visual do widget

O bichinho será desenhado em um canvas próprio de **66 × 80 pixels** (5.280 pontos), dentro de uma moldura maior do widget. A largura aumentou em 10% sobre a proposta inicial de 60 × 80. A composição reservará faixas de interface ("ribbons") superiores e inferiores para informações e ações, com opção de faixas laterais. O espaço do personagem terá margens seguras para não ficar coberto pelos ribbons. A moldura e os ribbons pertencem ao layout/tema do widget, não à arte individual do personagem.

As dimensões externas da janela, a espessura das faixas e quais informações ficam em cada região serão validadas em protótipos visuais.

## Sistemas planejados

### Tempo, rotina e progresso offline

- As necessidades usam horas reais, não apenas o tempo em que o aplicativo está aberto.
- O horário de sono padrão proposto é das **22:00 às 08:00** (10 horas).
- A rotina de sono aprenderá gradualmente a partir das ações explícitas de colocar o bichinho para dormir e acordá-lo, usando a média móvel dos últimos **14 dias** e atualizando diariamente; o jogo não precisa monitorar atividade do Windows para isso.
- A adaptação começa com os primeiros registros e nunca permite menos de **8 horas de sono**.
- Ao abrir o widget, o jogo calcula o tempo transcorrido desde a última atualização e aplica o progresso offline.
- O cálculo deve considerar mudanças de dia, semana e horário, sem depender de o processo ficar executando em segundo plano.

Na primeira versão, todo o tempo transcorrido será simulado, inclusive ausências longas; doença e morte podem ocorrer enquanto o jogador estiver ausente. O jogo confiará no relógio do Windows, portanto alterações manuais nesse relógio também poderão avançar ou atrasar o estado do bichinho.

### Necessidades e cuidados

O bichinho terá indicadores visíveis para as necessidades principais. A lista inicial inclui:

- fome e alimentação;
- hidratação;
- sono e energia;
- higiene e sujeira;
- temperatura;
- qualidade da água (para espécies aquáticas);
- saúde;
- felicidade;
- cuidado bucal.

As ações de cuidado previstas são:

- oferecer aproximadamente **cinco refeições por dia**, em horários flexíveis;
- escolher entre vários alimentos, com preferências e rejeições por bichinho ou espécie;
- oferecer água;
- limpar xixi e cocô;
- dar banho **uma vez por dia**;
- escovar os dentes após cada refeição;
- respeitar a janela de sono.

As cinco refeições são uma meta flexível, não horários fixos nem limite rígido. A fome aumenta com o tempo sem comer, mas o bichinho só aceita comida quando estiver com fome. As demais quantidades e frequências também são metas iniciais de design. Cada espécie poderá ter seu próprio ritmo para cada necessidade chegar ao estado crítico; os tempos exatos serão balanceados para que o widget não exija atenção constante nem transforme cuidados repetidos em tarefas sem graça.

Comidas comuns alteram fome e podem alterar felicidade, mas não a saúde. Preferências serão definidas por espécie, com exceções opcionais por personagem: um alimento preferido dá bônus de felicidade e saciedade; um alimento neutro é consumido com os efeitos normais; um alimento rejeitado por gosto ainda pode ser consumido, mas reduz felicidade. Alimentos inadequados à espécie terão uma propriedade de risco à saúde separada. Os valores numéricos ainda serão balanceados.

Espécies terão um conjunto comum de necessidades e poderão ter necessidades específicas. Para o primeiro personagem aquático, **qualidade da água** será uma necessidade própria, visível e cuidável. A forma de cuidar dela e sua relação com o habitat ainda serão definidas.

### Felicidade e minijogos

Estão previstos **cinco minijogos universais**, um ligado a cada atributo de treino, para aumentar a felicidade. Os jogos dão **2 pontos** no atributo correspondente e geram menos fadiga que um treino dedicado; sessões de treino continuam sendo a forma principal de desenvolvê-los. Cada sessão deverá durar cerca de **30–90 segundos** e usar controles simples; as espécies poderão ter reações/animações próprias. Os jogos específicos ainda serão definidos.

### Saúde, doença e fim de vida

- Uma necessidade que permaneça em nível crítico poderá causar doença.
- A morte por fome ou privação de sono será indireta: necessidades críticas persistentes podem gerar doenças fatais se não forem tratadas.
- O bichinho também terá um limite de vida natural: a proposta atual é que **uma semana real corresponda a um ano de vida**, chegando ao fim da vida aos **54 anos** (aproximadamente 54 semanas reais).

Casos graves de doença poderão bloquear a evolução e/ou encurtar a vida do bichinho. As 54 semanas representam o limite natural proposto, não uma garantia de que todo bichinho viverá esse tempo. Cada necessidade que chegar ao crítico poderá causar uma doença correspondente; a doença começa após 12 horas críticas e, se a causa continuar, surge com certeza. Doenças diferentes podem coexistir e são tratadas separadamente. O primeiro catálogo Nerumi prevê três estágios visíveis e valores-base de progressão, morte e recuperação; esses números ainda precisam de balanceamento. O diagnóstico será apresentado por sintomas e pistas, que podem se sobrepor, sem revelar imediatamente o nome da doença ou o remédio correto; uma consulta gratuita na clínica confirma o diagnóstico exato, mas não indica o medicamento. O jogador também poderá tentar medicar sem diagnóstico, assumindo o risco de escolher o remédio errado. A descoberta do tratamento combinará pistas nas descrições dos medicamentos, observação dos sintomas e um caderno de descobertas persistente no perfil, compartilhado pelos bichinhos seguintes. Mesmo no nível crítico, a doença ainda poderá ser tratada se o bichinho não tiver morrido; primeiro é preciso corrigir a causa e depois administrar o remédio correto para iniciar a recuperação gradual. Corrigir a causa pausa a progressão até o remédio ser administrado. Usar o medicamento errado consome o item, acelera a doença e pode piorar a saúde. Ainda faltam revisar as pistas, sintomas específicos e intensidade dos efeitos dos tratamentos incorretos.

Os medicamentos específicos estarão disponíveis em um armário/clínica simples, sem moeda ou economia no protótipo. O estoque será ilimitado: o medicamento consumido poderá ser obtido novamente sem custo.

Quando um bichinho morrer, ele será guardado em um memorial com nome, espécie/forma final, idade e causa da morte. O jogador poderá escolher um novo ovo, mantendo a galeria e as conquistas do perfil.

### Espécies, nomes e evolução

O jogador poderá dar um nome ao bichinho. As categorias iniciais de personagens são:

- mamíferos;
- insetos;
- aves;
- répteis;
- aquáticos;
- alienígenas;
- dragões;
- robôs.

O plano prevê múltiplas evoluções para cada personagem. Uma idade mínima libera cada evolução; apenas doenças classificadas como graves podem bloquear a transição até a recuperação. Fora esse bloqueio, o histórico de cuidado e os treinos determinam a forma ou o caminho escolhido, sem adiantar ou atrasar a liberação por idade. As condições e os caminhos ainda serão especificados. Espécies e personagens poderão variar em preferências alimentares, aparência, personalidade e necessidades. A abordagem inicial será híbrida: haverá necessidades comuns e algumas necessidades ou ações exclusivas por espécie.

#### Modelo acordado de sete estágios

O modelo-base usa **sete estágios por caminho de vida** para todos os personagens:

| Ordem | Estágio | Papel |
|---|---|---|
| 1 | Ovo | Incubação antes da eclosão |
| 2 | Bebê | Primeira fase após nascer |
| 3 | Criança | Crescimento e primeiros treinos |
| 4 | Adulto | Forma adulta de referência |
| 5 | Evolução I | Primeiro nível de evolução após adulto |
| 6 | Evolução II | Segundo nível de evolução |
| 7 | Evolução III | Terceiro nível de evolução |

Assim, são quatro fases comuns de crescimento mais três níveis de evolução — não sete transformações obrigatórias. A idade começa na eclosão; o período no ovo é incubação separada e não conta para o limite de vida. Cada personagem terá uma forma em cada estágio do caminho; a idade mínima libera a transição, uma doença classificada como grave pode bloqueá-la até a recuperação, e treinamento e histórico de cuidado determinam a forma ou ramificação alcançada. As ramificações por atributos extremos podem começar já na Evolução I, com no máximo uma forma alternativa além do caminho natural em cada nível evolutivo. As idades mínimas serão configuráveis por personagem; a linha natural-base das três famílias aquáticas terá Criança na semana **1**, Adulto na **3**, Evolução I na **5**, Evolução II na **8** e Evolução III na **12** após a eclosão, com ajustes individuais possíveis. Isso deixa aproximadamente 42 semanas para viver na forma final. Como diretriz, o crescimento inicial será mais rápido e as evoluções posteriores mais espaçadas. Uma categoria não biológica ainda poderá representar visualmente o estágio "Ovo" como cápsula, semente ou outro invólucro.

O caminho natural dos Nerumi seguirá o tema de um **Guardião tranquilo**, marcado por um manto de nadadeiras sobrepostas que funciona como escudo fluido e se torna mais imponente nas evoluções. Na primeira ramificação alternativa, a forma estratégica e ágil exigirá **Inteligência ≥ 95** e **Agilidade/Coordenação ≥ 95**, com **Força, Vínculo/Socialização e Constituição ≤ 20**. Os valores atuais serão avaliados no instante da evolução, e também será necessário um histórico de cuidado consistente: no máximo **12 horas acumuladas** em estado crítico nos **7 dias anteriores**. Essa ramificação continuará com formas próprias nas Evoluções II e III, com corpo alongado, nadadeiras inclinadas para trás e marcas luminosas discretas; depois de entrar nela na Evolução I, o caminho fica fixo até a Evolução III. O caminho natural será priorizado quando os requisitos não forem alcançados.

### Galeria, ovos e descobertas

Cada forma Nerumi terá um nome próprio de fantasia aquática, elegante e com tom mítico, diferente do apelido individual escolhido pelo jogador; os nomes compartilharão a raiz **Neru-**.

Nomes provisórios aprovados para a linha inicial:

| Estágio | Caminho Guardião | Caminho estratégico/ágil |
|---|---|---|
| Ovo | Neruvéu | — |
| Bebê | Nerulume | — |
| Criança | Nerulira | — |
| Adulto | Nerumara | — |
| Evolução I | Nerudara | Neruvin |
| Evolução II | Neruvora | Nerucelis |
| Evolução III | Neruthal | Neruvyr |

Direção visual inicial aprovada como base para os sprites; poderá ser refinada durante a arte:

| Estágio | Caminho Guardião | Caminho estratégico/ágil |
|---|---|---|
| Ovo | Casca perolada creme, espiral turquesa e pequeno detalhe coral | Compartilhado |
| Bebê | Corpo em gota, cabeça grande, olhos escuros redondos e nadadeiras pequenas | Compartilhado |
| Criança | Corpo um pouco mais alongado; nadadeiras e cauda em leque crescem, surgem marcas coral | Compartilhado |
| Adulto | Silhueta serena e fluida, com nadadeiras longas e cauda ampla | Compartilhado |
| Evolução I | **Nerudara:** começa o manto de nadadeiras sobrepostas, como escudo | **Neruvin:** corpo mais esguio, nadadeiras inclinadas para trás e primeiros traços luminosos |
| Evolução II | **Neruvora:** manto se alarga e curva ao redor do corpo, com detalhe de crista coral | **Nerucelis:** perfil estreito, nadadeiras divididas em fitas e marcas luminosas mais organizadas |
| Evolução III | **Neruthal:** guardião imponente, manto amplo e fluido, mantendo a cauda em leque | **Neruvyr:** forma aerodinâmica e precisa, nadadeiras longas voltadas para trás e marcas luminosas nítidas |

Uma galeria reunirá os bichinhos disponíveis. Os ainda não descobertos aparecerão como silhuetas sem nome, acompanhadas por pistas que poderão ser reveladas gradualmente; o nome próprio só aparece quando a forma é descoberta. Conforme o jogador obtém, cuida e evolui seus bichinhos, novas entradas e formas poderão ser reveladas.

Os Nerumi não terão braços nem pernas; movimento e interação serão representados pelo corpo, pelas nadadeiras e pela cauda. A forma bebê terá olhos grandes e redondos, escuros, com pequenos brilhos. Com felicidade alta, abre a cauda em leque, ergue as nadadeiras e faz um movimento suave de nado; com felicidade baixa, deixa a cauda e as nadadeiras baixas ou dobradas e parece menos alerta. Com frio, recolhe as nadadeiras e a cauda e treme levemente; com calor, nada inquieta até a superfície.

O jogador escolherá a categoria do ovo (por exemplo, aquático), e cada categoria terá uma variedade de bichinhos possíveis. Cada personagem pertence a uma única categoria de ovo; dentro dela, todos têm o mesmo peso-base. O conteúdo é sorteado ao chocar: personagens inéditos recebem provisoriamente peso **2×**, mas repetidos continuam possíveis desde o início. Esse multiplicador será ajustado com testes de jogo. A entrada da criatura é revelada ao chocar o ovo; as formas evolutivas saem da silhueta conforme forem vistas. Variações de cor em repetidos serão cosméticas e não obrigatórias para completar a galeria.

A primeira categoria de ovos terá **três famílias evolutivas aquáticas**, para testar sorteios, repetidos e descobertas.

Conceitos iniciais: um monstro original com inspiração ampla em peixe beta; uma criatura baseada em polvo; e uma criatura baseada em água-viva. São referências de tema, não modelos para copiar; silhuetas e detalhes visuais próprios serão definidos no desenho. A família inspirada em peixe-beta, chamada **Nerumi**, foi escolhida para a primeira fatia jogável. Sua personalidade será tranquila e companheira. A forma bebê terá corpo em gota, cabeça grande e nadadeiras largas; nadadeiras longas e fluidas e uma cauda em leque serão traços recorrentes, embora cada evolução possa mudar bastante. A paleta-base será turquesa e creme, com detalhes coral nas bordas das nadadeiras e da cauda. Sua dieta será variada, com algas como alimento favorito, pequenos crustáceos como preferência secundária e baixa aceitação de alimentos secos ou duros, que quase não recuperam fome nem felicidade. A primeira ramificação alternativa será estratégica e ágil, favorecida por inteligência e agilidade altas. A criatura-polvo será esperta e muito curiosa, e a criatura-águas-vivas será energética; elas serão adicionadas após validar o primeiro ciclo.

A aptidão natural dos Nerumi será **Vínculo/Socialização**, reforçando seu perfil tranquilo e companheiro. Na eclosão, os valores-base provisórios serão Força **45**, Inteligência **45**, Agilidade/Coordenação **45**, Vínculo/Socialização **70** e Constituição **55**, na escala de 0 a 100.

#### Incubação

Os ovos terão uma etapa de incubação antes da eclosão. O habitat e a temperatura poderão influenciar o progresso da incubação; essa etapa deve acontecer de forma simples e passiva, sem criar mais uma obrigação diária. O objetivo é conectar ovos, habitats e temperatura e tornar a eclosão um momento especial.

O tempo-base de incubação será definido por categoria de ovo. Habitat e temperatura alterarão gradualmente o ritmo, mas não pausarão a incubação. Para os Nerumi, a incubação-base será de **24 horas reais**, contando também enquanto o jogo estiver fechado; o ovo será perolado creme, com uma espiral turquesa e um pequeno detalhe coral. Sua animação idle terá dois tamanhos alternados, criando um pulso suave.

### Treinamento e evolução cruzada

O jogador poderá treinar atributos visíveis como **força física**, **inteligência**, **agilidade/coordenação**, **vínculo/socialização** e **constituição**, em uma escala comum de **0 a 100**, acompanhando seu progresso no perfil do bichinho. Cada espécie terá valores-base que refletem suas aptidões naturais. Cada atributo tem seu próprio relógio: após **24 horas reais** sem praticá-lo, perde **10 pontos por dia** e pode cair de 100 a zero em dez dias de decaimento. Uma sessão dedicada acrescenta **10 pontos** a um único atributo escolhido. O treino principal de força será uma atividade estilizada de levantamento de peso, com equipamento visualmente adaptado a cada espécie, mas a mesma mecânica. O treino principal de inteligência será memorizar e repetir padrões. O treino principal de agilidade/coordenação será um percurso curto de obstáculos que exige timing e coordenação. Vínculo crescerá modestamente com cuidados cotidianos e com a interação dedicada de conversar e fazer carinho, com reações próprias por espécie. Constituição prolonga o período de tolerância antes do início de doenças e acelera a recuperação após tratamento, mas não estende o limite natural de 54 semanas; será treinada por uma atividade curta de resistência/endurance adaptada à espécie. Os cinco atributos podem influenciar os caminhos de evolução junto com o histórico de cuidado. A evolução será definida por combinações de limiares em vários atributos, não apenas pelo atributo mais alto. Cada espécie terá um caminho natural prioritário; evoluções alternativas só ocorrerão quando combinações extremas de atributos — tanto muito baixas quanto muito altas — quebrarem esse ciclo natural, como exceções/penalizações. Os limiares dessas exceções serão configuráveis por espécie.

Agilidade/coordenação, vínculo/socialização e constituição entram no primeiro protótipo: agilidade terá atividades motoras dedicadas, com minijogos dando ganhos pequenos como complemento; vínculo reforça a relação de companhia e cria possibilidades próprias de interação e evolução. Como cinco atributos já aumentam a complexidade, seus efeitos devem ser fáceis de entender e cada atividade pode desenvolver mais de um atributo de forma equilibrada.

As sessões de treino devem ser curtas, mostrar seu efeito nos atributos e gerar uma fadiga compartilhada entre os tipos de treino, que diminui com o tempo; dormir acelera a recuperação. Normalmente cabem duas ou três sessões dedicadas antes de a fadiga bloquear novos treinos; uma noite de sono deve restaurar o bastante para treinar novamente. O perfil exibe os atributos, enquanto pistas e tendências ajudam a antecipar evoluções sem revelar os limiares exatos. O objetivo é criar um sistema original de criação e evolução influenciado pelo treinamento, sem copiar regras específicas de outros jogos. A progressão deve ser legível e evitar que uma única rotina perfeita seja obrigatória.

### Biomas, habitats e temperatura

O jogo terá espécies aquáticas e um sistema de biomas e habitats. O jogo escolherá automaticamente um habitat inicial adequado para cada espécie, com possibilidade de personalização em uma etapa futura. O jogador poderá informar uma cidade ou região manualmente ou, se preferir e autorizar, usar a localização do Windows. A temperatura do ambiente acompanhará de forma aproximada o clima real dessa localização, consultando a cada hora um provedor público substituível. O Open-Meteo é o candidato inicial: o uso gratuito é não comercial e exige atribuição CC BY 4.0. No protótipo, o plano B será usar o último dado em cache ou uma temperatura neutra, sem um segundo provedor online; os termos e limites serão revistos antes da integração. O BitBuddy será mantido como projeto não comercial. Assim, o bichinho poderá sentir, de forma lúdica, quando está calor ou frio no mundo real.

Cada espécie poderá ter uma faixa de conforto própria e uma faixa crítica distinta. Fora do conforto, mas antes do crítico, o bichinho sente frio ou calor sem acumular risco de doença; o risco começa a acumular apenas além dos limites críticos. O risco cresce enquanto a exposição crítica continuar e mais rapidamente quanto mais extrema for a temperatura, mas a doença sempre surge por acúmulo, nunca de forma instantânea; corrigir a temperatura interrompe esse acúmulo e o risco diminui gradualmente enquanto o ambiente permanecer seguro. O indicador deve deixar claro se o bichinho está com frio, confortável ou com calor. O habitat terá isolamento térmico, que amortece e atrasa a influência da temperatura externa; o clima real ainda chegará ao ambiente gradualmente. O jogador poderá ajustar o ambiente com aquecedor ou ar-condicionado; banho poderá refrescar o bichinho e ficar ao sol poderá aquecê-lo. Essas ações e equipamentos também poderão passar do ponto.

Para a primeira família, os Nerumi, a faixa confortável inicial será **21–25 °C**, e os limites críticos serão abaixo de **16 °C** ou acima de **30 °C**. Ao ultrapassar um limite, o risco poderá chegar ao máximo em cerca de **12 horas** de exposição; temperaturas mais extremas aceleram o acúmulo, e o risco cai gradualmente quando o habitat volta à segurança. Esses valores são iniciais e poderão ser ajustados no balanceamento.

Para o protótipo, as três famílias aquáticas usarão um habitat aquático universal, sem separar água doce e salgada. A qualidade da água pertence ao habitat e é compartilhada por seus moradores. Ela piora gradualmente com a passagem do tempo e os resíduos dos bichinhos; filtros ajudam passivamente e o jogador pode recuperar a qualidade com limpeza ou troca manual da água. Hidratação continua sendo uma necessidade individual, separada da qualidade da água, e é recuperada passivamente enquanto o bichinho estiver em um habitat aquático adequado.

Para os Nerumi, a qualidade da água será exibida de 0 a 100; abaixo de **30**, entra em estado crítico e começa a acumular risco. Sem filtro, um habitat ocupado e em uso normal deve cair de 100 para crítico em cerca de **2 dias**; resíduos aceleram a queda. Um filtro básico aumenta esse intervalo em aproximadamente **1,5×** (cerca de 3 dias). Em água apenas no nível crítico, o risco pode chegar ao máximo em cerca de **12 horas**; água ainda mais suja acelera o acúmulo, e a recuperação do risco é gradual após a correção. A manutenção manual terá limpeza rápida, que recupera **20 pontos**, e troca completa, que leva a qualidade para **90/100**.

O clima será aproximado, não uma reprodução meteorológica exata. Ao reabrir o jogo, a primeira versão buscará a condição meteorológica atual e atualizará a temperatura do habitat naquele momento; não reconstruirá o histórico do clima durante o período offline. O clima será consultado a cada hora enquanto o widget estiver aberto. Sem conexão, será usada a última temperatura conhecida, identificada como desatualizada; se ainda não houver uma consulta salva, o habitat usará uma temperatura neutra. Ainda é necessário escolher o provedor específico e os limites e a duração necessários para chegar ao estado crítico; as condições de uso e os limites do serviço serão verificados antes da integração.

### Perfis e conquistas

- Um perfil simples identifica quem está usando o jogo.
- O aplicativo poderá manter vários perfis locais separados no mesmo computador.
- O perfil pode guardar progresso, bichinhos, conquistas e personalizações.
- Será possível exportar e importar manualmente um backup por perfil.
- Cada perfil terá apenas um bichinho ativo por vez; depois da morte, o jogador escolhe um novo ovo.
- O memorial preserva os bichinhos falecidos; a galeria e as conquistas continuam disponíveis para o próximo ovo.
- Conquistas podem reconhecer cuidados, evolução, minijogos, exploração de espécies e marcos de tempo.
- Conquistas dão badges e recompensas cosméticas; ovos e espécies são descobertos pela incubação e evolução, não por conquistas.
- O progresso deve continuar coerente mesmo que o computador fique desligado.

Os perfis e o progresso serão locais, sem sincronização entre computadores planejada.

### Histórico e explicações

O jogo deverá manter um diário curto de eventos importantes: cuidados, mudanças de estado, evolução e acontecimentos durante períodos offline. Ao retornar, o jogador deve conseguir entender as principais mudanças e suas causas, em vez de encontrar apenas um indicador alterado sem explicação. O diário deve resumir o que importa, sem transformar cada atualização de necessidade em uma notificação.

### Bloco de notas do jogador

Além do diário automático do bichinho, haverá um bloco de notas manual geral por perfil para o jogador registrar lembretes, ideias ou observações. As anotações são pessoais, permanecem ao trocar de bichinho e não alteram as necessidades nem a evolução.

### Personalização

O jogador poderá mudar elementos da aparência e dos controles, incluindo:

- botões e sua disposição;
- temas;
- molduras;
- fundos;
- outros itens visuais a definir.

Personalizações são exclusivamente visuais: botões, temas, molduras e fundos não alteram necessidades, atributos ou probabilidades. Algumas opções básicas ficam disponíveis desde o início; outras podem ser desbloqueadas por conquistas e progresso. Devem ser independentes dos dados do bichinho para que temas e itens possam ser adicionados sem mudar as regras de cuidado.

## Arte e ferramenta de criação

Uma ferramenta de desenvolvimento separada para criar bichinhos e suas evoluções é parte importante da visão do projeto. Ela deve facilitar a inclusão de conteúdo sem exigir alterações manuais em várias partes do jogo e exportar um pacote que o aplicativo possa carregar. A proposta inicial é um ZIP autocontido com um manifesto `character.json` e os recursos de arte referenciados por ele; os detalhes estão em [Formato de importação de personagens](docs/FORMATO_PERSONAGEM.md).

### Proposta inicial para o editor

- Desenhar em uma grade de **66 × 80 pixels** (5.280 pontos), com paleta inicial extensível.
- Criar blocos visuais tipados para personagens, ovos, comidas, itens, habitats e outros conteúdos; salvar e importar uma biblioteca de blocos.
- Usar o balde para preencher regiões conectadas com a cor selecionada; cada preenchimento deve ser uma única ação de desfazer.
- Ao criar um personagem, exigir arte para os sete estágios; formas alternativas nos estágios de evolução poderão ser adicionadas às ramificações.
- Manter os desenhos organizados por personagem, estágio e caminho de evolução.
- Visualizar a arte no tamanho real do widget, além de ampliada para edição.
- Criar sprites, animações simples por quadros e metadados associados a cada personagem, evolução e habitat.
- Visualizar a composição na moldura, com ribbons laterais opcionais.
- Cadastrar categorias de ovos, possíveis resultados, silhuetas da galeria e condições de desbloqueio.
- Definir atributos de treino e requisitos de evolução no conteúdo, em vez de espalhar essas regras pelo código.
- Validar o conteúdo criado antes da exportação: por exemplo, detectar sprites ou quadros de animação ausentes, evoluções incompletas e metadados obrigatórios faltando.
- Exportar o conteúdo validado em um formato que o aplicativo consiga carregar.

O canvas de 66 × 80 é a resolução inicial atual para os sprites. A ferramenta será separada do aplicativo. O primeiro conjunto de demonstração terá três famílias aquáticas, cada uma com os sete estágios; os nomes e os detalhes visuais ainda serão definidos. O pacote de biblioteca do editor (`.bbpack`) reúne blocos reutilizáveis; o formato final do personagem para o jogo continua previsto como ZIP com `character.json` e recursos, descrito em [Formato de importação de personagens](docs/FORMATO_PERSONAGEM.md).

## Direção técnica inicial

A primeira experiência será um aplicativo desktop nativo para Windows. A decisão de não usar Unity está definida; o protótipo do editor está sendo construído em WPF com .NET 10. A ferramenta de desenho será separada do widget e deverá exportar os pacotes de personagens. Perfis e progresso começarão salvos localmente, mas o modelo deve permitir considerar sincronização entre dispositivos no futuro.

Independentemente da camada de interface, a arquitetura deverá separar:

- regras e estado do bichinho;
- cálculo do tempo transcorrido e progresso offline;
- conteúdo configurável (espécies, alimentos, evoluções, habitats, biomas, jogos e conquistas);
- condições ambientais e regras de temperatura por espécie;
- dados de personagem versionados e carregados a partir de pacotes autocontidos;
- evolução baseada também no histórico de cuidado, além da idade;
- ovos, resultados aleatórios, galeria e progresso de coleção;
- atributos de treino, descanso e regras de evolução cruzada;
- registro de eventos relevantes para explicar mudanças do estado, inclusive offline;
- anotações pessoais salvas junto ao perfil;
- integração opcional com dados meteorológicos da localização escolhida e tratamento de períodos sem conexão;
- interface do widget;
- editor e fluxo de importação de arte;
- perfil e armazenamento local.

O estado persistido deve registrar uma referência temporal suficiente para calcular o progresso ao retornar. O cálculo offline deve ser determinístico e testável: dado o estado anterior e o intervalo transcorrido, o resultado precisa ser reproduzível.

O cálculo offline usa o relógio do Windows e aplica todo o intervalo transcorrido. Na primeira versão, mudanças manuais no relógio também podem afetar o progresso; não haverá uma fonte externa de tempo para distingui-las com segurança de uma ausência real.

## Plano de trabalho proposto

### Primeiro protótipo jogável — fatia vertical

Usar uma categoria de ovo aquático e uma família evolutiva completa para validar o fluxo principal de ponta a ponta:

1. Criar e validar no editor os sprites, animações e evoluções da família inspirada em peixe-beta.
2. Exportar o conteúdo e carregá-lo no widget.
3. Escolher o ovo aquático, chocar a criatura e registrar a descoberta na galeria.
4. Implementar necessidades comuns e específicas, incluindo qualidade da água.
5. Usar um habitat adequado, temperatura gradual e ações para aquecer ou refrescar.
6. Testar os cinco atributos de treino, evolução baseada no histórico, progresso offline e explicações no diário; incluir pelo menos uma ramificação.

Esse protótipo deve validar se as partes mais características do BitBuddy funcionam juntas. Depois, serão adicionadas as outras duas famílias para testar a variedade de ovos, repetidos e descobertas.

### Etapa 1 — Definir o produto

- Definir o escopo de conteúdo e os formatos exportados pelo editor.
- Definir a duração aproximada de cada estágio e as condições de ramificação.
- Especificar indicadores, limites críticos e regras de tempo.
- Definir como aprender a rotina de sono e comunicar consequências graves.
- Definir regras iniciais para ovos, coleção, treinamento e evolução cruzada.

### Etapa 2 — Protótipo de interação e arte

- Construir primeiro a ferramenta separada de criação, animação, validação e exportação de conteúdo.
- Validar a leitura do canvas 66 × 80 dentro da composição maior do widget.
- Prototipar moldura, áreas seguras e ribbons superiores/inferiores, com laterais opcionais.
- Finalizar os campos do manifesto versionado para o pacote ZIP.
- Definir como cadastrar os sete estágios, ramificações de evolução, animações, variações de cor, ovos e dados de incubação.
- Validar que o aplicativo consegue carregar os personagens exportados pelo editor e apresentar erros de conteúdo de forma clara.
- Criar a família inspirada em peixe-beta, cobrindo os sete estágios, para a primeira fatia jogável; adicionar as outras duas famílias após validar o ciclo principal.

### Etapa 3 — Simulação básica

- Implementar estado persistente, relógio e progresso offline.
- Permitir que a simulação completa offline provoque doença ou morte.
- Implementar necessidades, alimentação, água, qualidade da água e sono.
- Implementar ovos aleatórios, incubação, galeria de silhuetas com pistas e desbloqueios básicos.
- Permitir variações de cor colecionáveis em alguns bichinhos repetidos.
- Validar limites e transições de estado com testes.

### Etapa 4 — Cuidado e conteúdo

- Adicionar higiene, banho, cuidado bucal, saúde e doenças.
- Adicionar espécies, preferências alimentares, nome, evolução baseada no histórico, habitats e temperatura.
- Adicionar treinamento físico, mental, de agilidade/coordenação e de vínculo, recuperação e caminhos de evolução cruzada.
- Adicionar diário de eventos e explicações para mudanças ocorridas enquanto o jogador estava ausente.
- Adicionar o bloco de notas manual do jogador.
- Ajustar frequências para que o cuidado seja sustentável.

### Etapa 5 — Diversão e retenção

- Criar os cinco minijogos.
- Adicionar perfis e conquistas.
- Adicionar temas, molduras, fundos e configuração de controles.

### Etapa 6 — Polimento

- Testar uso prolongado e retornos após períodos offline.
- Melhorar acessibilidade (sem depender apenas de cores), feedback de estado e desempenho.
- Documentar como criar e adicionar novos conteúdos.

## Checklist da construção base

Use este checklist para acompanhar a fundação do projeto. A ordem vai da definição das regras até uma fatia jogável ponta a ponta; os números e limites de balanceamento podem ser calibrados depois.

### 1. Fechar as regras do primeiro protótipo

- [x] Adotar sete estágios por caminho: ovo, bebê, criança, adulto e três níveis de evolução.
- [ ] Definir duração aproximada de cada estágio e quando cada transição pode acontecer.
- [ ] Definir como treinamento, cuidados e condições de saúde influenciam caminhos de evolução e ramificações.
- [ ] Fechar necessidades comuns e específicas do primeiro personagem aquático, incluindo qualidade da água e temperatura.
- [ ] Definir regras iniciais de ovo, incubação, sorteio, repetidos, variações de cor e desbloqueios na galeria.
- [x] Definir a variedade inicial como três famílias aquáticas para testar ovos aleatórios.
- [ ] Definir identidades, conceitos visuais e conteúdo completo para as três famílias.

### 2. Definir o contrato de conteúdo e importação

- [x] Definir o pacote importável como ZIP autocontido com `character.json` e recursos de arte.
- [x] Criar o formato provisório `.bbpack` para bibliotecas modulares de blocos visuais, com tipos de personagem, ovo, comida, item, habitat e outro.
- [x] Formalizar em JSON Schema v1 a identidade, o ovo, as formas e os caminhos evolutivos declarativos, com exemplo Nerumi validado.
- [x] Definir `schemaVersion` inteiro, IDs estáveis independentes dos nomes e política explícita de compatibilidade/migração.
- [ ] Definir os campos obrigatórios do manifesto e as referências a artes e animações.
- [x] Documentar a estrutura conceitual de formas, estágios e caminhos evolutivos declarativos sem código executável embutido.
- [x] Implementar validador C# independente para referências entre formas/caminhos e recursos do ZIP (`CharacterPackageValidator`).
- [x] Decodificar as artes referenciadas e exigir uma imagem estática 66 × 80, limitada a 4 MB.
- [ ] Integrar a validação ao fluxo de exportação/importação do editor.
- [ ] Incluir necessidades, preferências alimentares, habitats, limites de temperatura, qualidade da água, ovos, atributos de treino e condições de evolução.
- [ ] Definir resolução final, transparência, animação, paletas e convenções de nome/caminho dos recursos visuais.
- [ ] Criar um exemplo completo e validável de personagem aquático com os sete estágios.

### 3. Construir o editor e o fluxo de conteúdo

- [x] Desenhar sprites em uma grade de 66 × 80 pixels com paleta inicial extensível e balde de preenchimento.
- [x] Criar blocos visuais de personagem, ovo, comida, item, habitat ou outro tipo e salvar/importar bibliotecas `.bbpack`.
- [x] Editar os sete estágios e pré-visualizar a arte ampliada na composição do widget.
- [ ] Exigir a criação dos sete estágios ao cadastrar um personagem.
- [x] Adicionar, duplicar, remover e pré-visualizar quadros por arte; o `.bbpack` versão 2 salva quadros adicionais e continua importando bibliotecas versão 1.
- [ ] Configurar a duração dos quadros e criar variações de cor.
- [ ] Editar as ramificações de evolução e os requisitos de cada transição.
- [x] Pré-visualizar a moldura e os ribbons, com faixas laterais opcionais.
- [ ] Configurar ovos, pesos de sorteio, incubação, silhuetas e pistas da galeria.
- [ ] Validar IDs, estágios ausentes, caminhos incompletos, metadados e recursos inexistentes.
- [ ] Exportar o ZIP e testar sua importação sem depender de arquivos externos ao pacote.

### 4. Implementar a simulação e o estado persistente

- [ ] Salvar perfil, nome, estado, inventário, coleção, atributos, notas e referência temporal localmente.
- [ ] Implementar avanço determinístico do tempo real e simulação offline.
- [ ] Implementar fome, hidratação, sono, higiene, temperatura e qualidade da água.
- [ ] Implementar alimentação, cuidados, descanso e treinamentos de força, inteligência, agilidade/coordenação, vínculo e constituição.
- [ ] Implementar ovos, incubação, sorteio com preferência por inéditos, repetidos e variações de cor.
- [ ] Implementar galeria, desbloqueios, caminhos de evolução e pistas.
- [ ] Implementar doenças, medicamentos consumíveis específicos, recuperação gradual, morte e limite natural de idade.
- [ ] Registrar mudanças importantes para o diário automático e manter separado o bloco de notas do jogador.
- [ ] Ligar temperatura ao clima atual aproximado, com localização opcional, cache e comportamento sem conexão.

### 5. Montar o widget e validar a fatia vertical

- [ ] Mostrar bichinho, nome, estágio, humor e necessidades prioritárias de forma legível.
- [ ] Deixar ações frequentes acessíveis rapidamente e não comunicar estados só por cor.
- [ ] Implementar uma família aquática completa na primeira fatia jogável: escolher o ovo, incubá-lo, chocá-lo e registrar a descoberta; expandir para as outras duas após validar o ciclo.
- [ ] Cuidar, treinar e evoluir o personagem através dos sete estágios, incluindo pelo menos uma ramificação.
- [ ] Testar retorno após períodos offline e explicar no diário as mudanças relevantes.
- [ ] Verificar que o pacote exportado pelo editor é o mesmo que o widget importa.

### 6. Testar, proteger e preparar expansão

- [ ] Testar cada transição, necessidade crítica, caminho de evolução e caso de importação inválida.
- [ ] Testar limites de tempo: sono, virada de dia, semanas de idade e longos períodos offline.
- [ ] Testar as probabilidades de ovos, repetidos, inéditos e variações de cor.
- [ ] Testar falha de rede/localização e uso do último clima disponível.
- [ ] Testar acessibilidade, escala do widget, desempenho e persistência após fechar/reabrir.
- [ ] Documentar como criar, validar, versionar e adicionar novos pacotes de personagens.

## Ideias para explorar depois

Estas ideias não fazem parte do escopo confirmado; são possibilidades para enriquecer o projeto após o ciclo básico estar divertido:

- personalidades que influenciam preferências e reações;
- pequenas histórias e lembranças do bichinho;
- objetos de decoração e colecionáveis;
- ciclos de clima ou eventos sazonais;
- tarefas opcionais e objetivos semanais;
- animações de humor e reações ao horário do jogador;
- necessidades equivalentes para espécies não biológicas (por exemplo, manutenção ou recarga para robôs), sem forçar banho, refeições ou escovação a todos os personagens.

## Decisões em aberto

1. Revisar as pistas e sintomas específicos de cada doença e definir a intensidade dos efeitos dos medicamentos incorretos.
2. Quais necessidades exclusivas cada categoria terá — por exemplo, recarga e manutenção para robôs?
3. Confirmar o Open-Meteo como provedor inicial e revisar seus termos/limites antes da integração.
4. Os limites de temperatura do Nerumi (15 °C crítico, 22–28 °C confortável, 35 °C crítico) são provisórios; falta balancear acúmulo/recuperação e definir faixas para outras espécies.
5. Quais sinais de cuidado e combinações extremas de atributos definirão cada caminho evolutivo, evitando regras punitivas?
6. O multiplicador provisório de 2× para personagens inéditos deixa a descoberta frequente sem tornar repetidos raros demais?
7. Quais serão as regras e os temas dos cinco minijogos universais?
8. Quais idades e requisitos alternativos serão usados por cada uma das três famílias, além da linha-base?
9. Quais campos obrigatórios terá o manifesto e como o aplicativo validará e carregará o pacote ZIP?
10. Quais serão os nomes e os conceitos visuais detalhados das três famílias aquáticas?
11. Qual será o tamanho externo final da janela e de cada ribbon?
12. Qual formato e validação serão usados para os backups individuais de perfil?

## Estado atual

O projeto já tem um protótipo inicial do editor WPF em `src/BitBuddy.Editor`: canvas 66 × 80 com grade e transparência, paleta extensível, lápis/borracha/balde, desfazer/refazer, seleção dos sete estágios e pré-visualização da moldura com ribbons laterais opcionais. As artes também aceitam quadros adicionais, com controles para duplicar, remover, navegar e pré-visualizar uma animação em loop. Bibliotecas `.bbpack` versão 2 salvam os quadros adicionais e a importação continua aceitando versão 1; blocos de personagem, ovo, comida, item, habitat e outros podem ser criados e editados. A importação mescla blocos e rejeita a base inteira se encontrar IDs repetidos.

O primeiro conteúdo demonstrativo é o bloco de ovo animado [Neruvéu](content/Nerumi/Neruveu.bbpack): duas poses de pulsação em 66 × 80, com espiral turquesa, casca perolada e detalhe coral. A [prévia PNG](content/Nerumi/Neruveu-preview.png) está ampliada em nearest-neighbor apenas para facilitar a inspeção.

O bloco de trabalho da família de personagem [Nerumi](content/Nerumi/Nerumi.bbpack) reúne o ovo animado e os sprites do bebê **Nerulume** e da criança **Nerulira**, todos em 66 × 80. O pacote com os [caminhos visuais completos](content/Nerumi/Nerumi-Caminhos.bbpack) acrescenta o adulto **Nerumara** e as três evoluções naturais (**Nerudara**, **Neruvora**, **Neruthal**) e alternativas estratégicas/ágeis (**Neruvin**, **Nerucelis**, **Neruvyr**). Ele contém dois blocos de personagem com ovos e estágios iniciais compartilhados e sprites próprios nas evoluções. Consulte as prévias do [caminho Guardião](content/Nerumi/Nerumi-Guardiao-preview.png) e do [caminho Estratégico](content/Nerumi/Nerumi-Estrategico-preview.png).

O contrato v1 para identidade, ovo, formas, caminhos, saúde e temperatura do habitat está no [JSON Schema](docs/schemas/character-v1.schema.json), com um [manifesto Nerumi de exemplo](docs/examples/nerumi.character.json). O [pacote ZIP demonstrador Nerumi](content/Nerumi/Nerumi-Demo.zip) combina esse manifesto com artes PNG convertidas dos blocos visuais `.bbpack` e é validado pelo serviço independente [CharacterPackageValidator](src/BitBuddy.Editor/Content/CharacterPackageValidator.cs), que exige imagens estáticas de 66 × 80 pixels. O ZIP é um artefato de demonstração; exportação/importação ainda não está integrada ao editor.

Os `.bbpack` guardam nomes, tipos, desenhos e quadros adicionais de animação. A prévia usa duração fixa de 500 ms por quadro. Propriedades específicas de jogo (por exemplo, nutrição de comidas ou regras de incubação) ainda não estão no editor. No fluxo de autoria também faltam exigir os sete estágios desenhados, configurar durações e editar ramificações. O exportador final do pacote de personagem ainda não existe.

Para executar o editor no Windows com o .NET 10 SDK:

```powershell
dotnet run --project src\BitBuddy.Editor\BitBuddy.Editor.csproj
```

Decisões e direções já registradas:

- começar com uma janela compacta no Windows e perfis salvos localmente;
- simular todo o tempo offline, inclusive permitindo consequências fatais e confiando no relógio do Windows;
- aprender automaticamente a rotina de sono, respeitando o mínimo de 8 horas;
- aprender a rotina de sono pelas ações explícitas de dormir/acordar, observadas por 14 dias, sem monitoramento de atividade do Windows;
- usar necessidades comuns e algumas específicas por espécie;
- incluir espécies aquáticas, qualidade da água e habitats/biomas que influenciam a temperatura;
- usar aproximadamente o clima real da localização escolhida (informada manualmente ou obtida com permissão do Windows), buscando o clima atual ao reabrir;
- escolher automaticamente um habitat inicial por espécie; permitir ajustes graduais de temperatura com banho, sol, aquecedor e ar-condicionado;
- oferecer ovos escolhidos por categoria, resultados aleatórios, uma galeria de silhuetas e desbloqueios por descoberta e evolução;
- favorecer bichinhos ainda não descobertos nos ovos, mantendo uma chance menor de repetição;
- incluir variações de cor colecionáveis nos bichinhos repetidos, incubação passiva e pistas graduais na galeria;
- mostrar atributos de força, inteligência, agilidade/coordenação, vínculo/socialização e constituição, considerando o treinamento na evolução e possíveis caminhos cruzados;
- registrar eventos importantes para explicar mudanças offline e oferecer um bloco de notas manual separado;
- priorizar um editor WPF próprio, separado do widget, com grade 66 × 80, balde de preenchimento e biblioteca modular de blocos; a arte obrigatória dos sete estágios ainda será validada antes da exportação;
- adotar um pacote ZIP autocontido com manifesto `character.json` e sete estágios por caminho de vida;
- compor o widget com moldura e ribbons de interface superiores/inferiores, com laterais opcionais;
- usar WPF/.NET 10 para o protótipo desktop Windows; Unity não será a base inicial;
- criar um personagem aquático completo como conteúdo inicial;
- focar a primeira fatia jogável em uma família aquática completa e adicionar as outras duas após validar o ciclo principal;
- permitir que doenças graves atrasem a evolução e/ou encurtem a vida.

Ainda precisam ser definidos o balanceamento, a fonte meteorológica, a frequência de atualização, o comportamento sem conexão, as regras de qualidade da água e evolução, o nome e o conceito visual do primeiro personagem, o tamanho final da janela, a arquitetura e o formato do conteúdo.
