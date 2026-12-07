# Formato de importação de personagens

**Status:** o editor já tem um pacote inicial de biblioteca `.bbpack` para organizar blocos visuais. O JSON Schema Draft 2020-12 v1 cobre identidade, formas, evolução, saúde e a faixa térmica inicial do habitat Nerumi. O pacote demonstrador [`Nerumi-Demo.zip`](../content/Nerumi/Nerumi-Demo.zip) reúne o manifesto, esses dados e artes reais convertidas dos blocos visuais; passou pelo validador manual do editor. Exportação/importação final e os demais grupos de dados ainda não estão implementados.

## Biblioteca modular do editor

O editor trabalha com blocos visuais reutilizáveis de tipos `character`, `egg`, `food`, `item`, `habitat` e `other`. Um bloco de personagem contém arte para os sete estágios; os outros tipos contêm uma arte principal. Cada arte usa inicialmente a grade de **66 × 80 pixels**. O primeiro quadro fica em `artwork`; quadros adicionais opcionais são armazenados em `additionalFrames`, associados à chave daquela arte.

Uma biblioteca é salva como arquivo `.bbpack`, um ZIP autocontido que contém `library.json`:

```text
minha-base.bbpack
└── library.json
```

O manifesto da biblioteca contém `schemaVersion` e uma lista de blocos. Cada bloco possui ID estável, nome, tipo e arte como cores ARGB por pixel; `null` representa transparência. A versão 2 pode guardar quadros adicionais por arte; a versão 1 continua sendo aceita e é carregada como arte estática. Salvar sempre grava a versão 2. A prévia de animação do editor usa 500 ms por quadro; essa duração ainda não é configurável nem armazenada no `.bbpack`. A biblioteca salva apenas dados visuais e de identificação: propriedades de jogo, como nutrição de comidas e regras de incubação, serão adicionadas quando seus modelos forem definidos.

Importar uma `.bbpack` mescla os blocos na biblioteca aberta. Se algum ID já existir, a importação inteira é rejeitada sem alterações; isso evita sobrescrever conteúdo silenciosamente. O formato é versionado para permitir sua evolução.

Esse pacote é a base de trabalho do editor, não substitui o formato final do personagem usado pelo jogo. O pacote final continua planejado como ZIP autocontido com manifesto `character.json` e recursos referenciados.

## Pacote final de personagem

Cada personagem ou família evolutiva será importado como um único pacote ZIP autocontido. O pacote contém um manifesto JSON com os dados do personagem e os arquivos de arte referenciados pelo manifesto. Assim, o JSON continua legível e validável, sem embutir imagens em Base64 nem depender de caminhos fora do pacote.

```text
<character-id>.zip
├── character.json
└── assets/
    ├── stages/
    ├── animations/
    └── palettes/
```

O ZIP está escolhido como contêiner inicial do personagem. `character.json` é o nome acordado para o manifesto.

## Sete estágios por caminho de vida

Cada caminho evolutivo percorre sete estágios nesta ordem:

1. `egg` — Ovo
2. `baby` — Bebê
3. `child` — Criança
4. `adult` — Adulto
5. `evolution_1` — Evolução I
6. `evolution_2` — Evolução II
7. `evolution_3` — Evolução III

Os quatro primeiros representam crescimento; os três últimos são níveis de evolução. Pode haver mais de uma forma em um nível evolutivo e vários caminhos possíveis após a forma adulta. Um personagem não biológico pode representar o primeiro estágio visualmente como cápsula ou outro invólucro, mantendo o mesmo identificador de estágio.

O pacote deve descrever as formas e as transições entre elas como dados. Cada transição aponta para formas existentes e declara suas condições de forma estruturada. A idade mínima libera a transição; apenas doenças classificadas como graves podem bloqueá-la até a recuperação. Fora esse bloqueio, cuidados e treinos selecionam a forma ou o caminho sem adiantar ou atrasar a liberação por idade. As idades mínimas são configuráveis por personagem. Ramificações por atributos extremos podem começar na Evolução I, com no máximo uma forma alternativa além do caminho natural em cada nível evolutivo. Não deve conter código executável para determinar a evolução.

A idade de vida começa na eclosão. A incubação do ovo é controlada separadamente e não consome o limite natural de vida.

O estágio Bebê começa no instante da eclosão e, por isso, sua idade mínima é sempre zero. Os marcos das fases seguintes são configuráveis por personagem.

Como diretriz inicial, o crescimento será mais rápido nas primeiras fases e as evoluções posteriores serão mais espaçadas, reservando tempo para viver na forma final. A linha natural-base das três famílias aquáticas marca Criança na semana 1, Adulto na 3, Evolução I na 5, Evolução II na 8 e Evolução III na 12 após a eclosão. Os marcos são configuráveis por personagem.

### Rascunho estrutural do manifesto v1

O manifesto representa a **família** como unidade de importação. Uma família possui um catálogo de formas com IDs próprios e uma ou mais sequências evolutivas que referenciam esses IDs. Assim, formas compartilhadas, como Bebê, Criança e Adulto dos Nerumi, são definidas uma vez no pacote final; cada caminho só referencia as formas exclusivas de suas evoluções. Os dois blocos de personagem no `.bbpack` atual são conveniências de edição visual, não o modelo final de família.

O exemplo canônico dos Nerumi está em [docs/examples/nerumi.character.json](examples/nerumi.character.json) e valida contra o [JSON Schema v1](schemas/character-v1.schema.json). O pacote demonstrador inclui as artes PNG reais correspondentes aos caminhos indicados no manifesto.

Contrato conceitual deste rascunho:

- `schemaVersion` versiona o `character.json`; é independente da versão do manifesto de biblioteca `library.json` do `.bbpack`.
- `id` da família e IDs de forma são identificadores estáveis, únicos no pacote e em slug ASCII; nomes exibidos não são usados como IDs.
- `forms` é a fonte única de nomes, estágios, idades mínimas e referências de arte. Várias formas podem usar o mesmo estágio, desde que pertençam a caminhos distintos.
- `egg.formId` referencia a forma visual do ovo; `hatchFormId` identifica a forma recebida na eclosão. As horas de incubação não contam como idade de vida.
- `sharedFormIds` lista Bebê, Criança e Adulto compartilhados. Cada `evolutionPath.formIds` lista, em ordem, uma forma de cada nível evolutivo a partir da Evolução I.
- `minimumAgeWeeks` é idade mínima após a eclosão e libera a transição para aquela forma; não antecipa nem atrasa com base em treino ou cuidados. Doença grave pode bloqueá-la enquanto persistir.
- Exatamente um caminho é o padrão. Caminhos condicionais são avaliados ao liberar a Evolução I, em prioridade decrescente; se nenhum se qualificar, usa-se o padrão. Os valores de atributos são os atuais naquele instante; o histórico de criticidade é a soma de horas críticas nos sete dias anteriores.
- `selection.all` exige que todas as condições sejam verdadeiras. `metric` e `op` serão enums validados, não expressões livres. Nenhum script ou código executável será permitido no conteúdo.
- O caminho selecionado é gravado no estado salvo da criatura e permanece fixo até a Evolução III; esse estado da partida não pertence ao pacote de definição.
- Caminhos e IDs de formas devem referenciar entradas existentes; cada caminho deve ter uma forma válida para Evoluções I, II e III, respeitando a ordem dos estágios e as idades. Referências de arte devem apontar apenas para arquivos existentes dentro do ZIP.

Os valores de idade, os limiares de evolução e a faixa térmica inicial no exemplo refletem a proposta-base Nerumi. O schema v1 é deliberadamente fechado (`additionalProperties: false`) e cobre identidade, ovo, formas, evolução, saúde e temperatura do habitat. Parâmetros de progressão de necessidades, alimentação, qualidade da água, isolamento, atributos, animações e incubação ainda serão especificados antes da primeira versão final do pacote.

## Informações do manifesto

O `character.json` será a fonte de dados para o editor, o validador e o jogo. O rascunho prevê os seguintes grupos:

| Grupo | Informações necessárias |
|---|---|
| Formato e identidade | Versão do esquema, ID estável, nome, categoria de espécie e descrição |
| Personalidade | Traços comportamentais usados para interações, animações e pistas de evolução |
| Necessidades | Necessidades comuns/específicas, tempo por espécie até o crítico e período de tolerância antes da doença |
| Ovos | Uma categoria de ovo por personagem; chance-base igual dentro da categoria, antes do bônus provisório de 2× para personagens inéditos |
| Formas e estágios | IDs estáveis, um dos sete estágios, nome de exibição, idade mínima e referências de arte |
| Evolução | Formas compartilhadas e caminhos ordenados; seleção declarativa por condições tipadas, prioridade e caminho padrão |
| Animações | ID, quadros em ordem, referências aos arquivos e duração dos quadros |
| Variações visuais | Paletas ou sprites alternativos, incluindo variações de cor colecionáveis |
| Preferências | Alimentos preferidos ou rejeitados e outras preferências específicas |
| Ambiente | Habitats compatíveis, faixa de temperatura confortável, isolamento térmico e qualidade da água compartilhada no habitat |
| Treinamento | Valores-base por espécie/afinidades por atributo na escala 0–100: força, inteligência, agilidade/coordenação, vínculo/socialização e constituição (amplia a tolerância pré-doença e acelera recuperação, sem alterar o limite de idade) |
| Incubação | Dados necessários para relacionar o ovo ao habitat e à temperatura durante a incubação |
| Saúde e doenças | Doenças associadas a necessidades críticas, estágios visíveis, gravidade/efeitos definidos e referências aos tratamentos consumíveis específicos |
| Pistas de evolução | Tendências ou dicas para ajudar o jogador sem revelar os limiares exatos |

O manifesto guarda os dados próprios do conteúdo. Perfil, nome dado pelo jogador, necessidades atuais, resultado sorteado para um ovo específico, notas e estado salvo da partida pertencem ao armazenamento do aplicativo, não ao pacote de definição do personagem. A incubação terá duração-base por categoria de ovo; habitat e temperatura modificam o ritmo gradualmente, sem pausá-la.

### Decisões de comportamento de alimentos

Esses campos ainda não fazem parte do `.bbpack`; estão registrados para a próxima versão dos blocos de comida:

- Efeitos comuns incluem saciedade e felicidade; comida comum não altera a saúde.
- A preferência é herdada da espécie, com exceções opcionais por personagem.
- Comida preferida dá bônus de felicidade e saciedade; comida neutra é consumida normalmente, sem bônus.
- Comida rejeitada por gosto ainda pode ser consumida, mas reduz felicidade.
- Alimento inadequado à espécie tem um campo de risco à saúde separado da preferência.
- Cerca de cinco refeições por dia é uma meta flexível, sem horários fixos nem limite rígido; o bichinho só aceita comida quando está com fome.

### Decisões de habitat e incubação

- O tempo de incubação tem um valor-base por categoria de ovo; habitat e temperatura alteram seu ritmo gradualmente, sem pausá-lo.
- O isolamento do habitat amortece e atrasa as variações da temperatura externa.
- A qualidade da água é compartilhada no habitat, degrada com o tempo e resíduos, e é recuperada por filtro passivo e limpeza/troca manual.
- Para espécies aquáticas, hidratação individual e qualidade da água do habitat são necessidades distintas.
- A hidratação de um aquático se recupera passivamente enquanto ele estiver em um habitat aquático adequado; a qualidade da água segue uma mecânica separada.
- As três famílias aquáticas iniciais usarão um habitat universal, sem separar água doce e salgada.
- Cada espécie terá faixas distintas de conforto e de temperatura crítica. Para o primeiro Nerumi, ficam como valores provisórios **22–28 °C** de conforto e frio/calor críticos abaixo de **15 °C** ou acima de **35 °C**. Fora do conforto, mas antes do crítico, o bichinho sente frio/calor sem acumular risco de doença. Exceder o limite crítico acumula risco; a doença só começa após 12 horas críticas, nunca instantaneamente. Corrigir a temperatura interrompe o acúmulo e o risco diminui gradualmente enquanto o ambiente permanecer seguro. Os limites de outras espécies, o efeito do isolamento e o ritmo de recuperação ainda serão definidos.
- O clima externo será aproximado, consultado a cada hora enquanto o widget estiver aberto e atualizado ao reabrir, sem reconstruir o histórico offline. O Open-Meteo é o candidato inicial para o projeto não comercial; requer atribuição CC BY 4.0 e terá seus termos/limites revistos antes da integração. A integração será substituível. Sem conexão, mantém a última temperatura conhecida com aviso de dado desatualizado; sem histórico, usa uma temperatura neutra do habitat. O protótipo não terá um segundo provedor online.

### Decisões de doenças e tratamento

- Cada doença terá um tratamento específico, representado por um medicamento consumível.
- Cada necessidade que atingir o nível crítico poderá causar uma doença correspondente. O primeiro catálogo Nerumi e seus tempos-base estão registrados na seção a seguir; pistas médicas e balanceamento ainda serão revisados.
- A doença começa apenas se a necessidade permanecer crítica durante um período de tolerância configurável por espécie e necessidade.
- Se a tolerância terminar e a causa continuar, a doença surge com certeza; o início não depende de sorteio.
- Doenças distintas podem coexistir e são tratadas separadamente.
- Todas as doenças usam três estágios visíveis — inicial, avançado e crítico —; o nível crítico é o aviso para o jogador agir, sem um aviso separado de morte.
- O tempo entre os estágios e entre o nível crítico e a morte será configurável por doença.
- A gravidade e os efeitos são definidos por doença no conteúdo, não sorteados durante a partida.
- O jogador verá sintomas e pistas, mas não receberá imediatamente o nome da doença nem a indicação do remédio correto.
- Algumas pistas/sintomas podem se sobrepor entre doenças.
- Uma consulta gratuita na clínica revela o diagnóstico exato, mas não indica o medicamento correto.
- O jogador pode tentar administrar um medicamento sem diagnóstico, assumindo o risco de errar.
- A descoberta do tratamento combina pistas nas descrições dos medicamentos, observação dos sintomas e um caderno de descobertas.
- O caderno médico é persistente por perfil e permanece disponível para os bichinhos seguintes.
- Qualquer doença pode se tornar fatal se não receber tratamento adequado.
- Fome e privação de sono não causam morte direta; necessidades críticas persistentes podem gerar doenças fatais.
- A doença ainda pode ser tratada no nível crítico se o bichinho não tiver morrido.
- Cada doença define se o tratamento exige uma dose ou um curso com múltiplas doses.
- A duração da recuperação será configurável por doença.
- A causa deve ser corrigida antes de administrar o medicamento correto; corrigir a causa pausa a progressão até o remédio ser administrado.
- A recuperação será gradual, com duração configurável por doença.
- Os medicamentos estarão disponíveis em uma clínica/armário com estoque ilimitado e sem economia no protótipo; após o uso, podem ser obtidos novamente sem custo.
- O medicamento incorreto é consumido, acelera a doença e pode piorar a saúde.
- A magnitude dos efeitos de medicamentos incorretos ainda será definida. Os dados de saúde do pacote final e os metadados dos blocos de medicamento ainda não fazem parte do `.bbpack`.

### Primeiro catálogo de saúde (rascunho Nerumi)

O manifesto inclui um gatilho para cada indicador negativo documentado: fome, hidratação, sono, higiene, temperatura baixa, temperatura alta, qualidade da água, cuidado bucal e felicidade. Quando o indicador permanece crítico por **12 horas**, começa a condição correspondente. Os nomes de exibição e sintomas abaixo são propostas leves para o protótipo, não diagnósticos médicos reais:

- Fome: fraqueza por alimentação insuficiente, com anemia leve no estágio crítico.
- Hidratação: desidratação.
- Sono: cansaço acumulado.
- Higiene: irritação de pele.
- Temperatura baixa: resfriado que pode progredir até hipotermia; temperatura alta: mal-estar que pode progredir até hipertermia.
- Qualidade da água: indisposição aquática.
- Cuidado bucal: incômodo dentário.
- Felicidade crítica persistente: inquietação, que pode progredir para ansiedade leve e desânimo persistente.

Como valores iniciais, cada condição passa do estágio inicial ao avançado em **24 horas**, do avançado ao crítico em mais **24 horas** e pode causar morte após **48 horas no crítico sem tratamento**. A recuperação leva **24 horas** após corrigir a causa e administrar uma dose correta. Cada doença possui um medicamento exclusivo. Os nomes dos medicamentos e o balanceamento destes tempos ainda precisam de revisão.

## Recursos de arte

- Todos os caminhos de recursos são relativos à raiz do pacote.
- A arte-base deverá suportar transparência e visualização ampliada no editor.
- O canvas de cada personagem será de **66 × 80 pixels**, desenhado sobre uma grade editável; a largura foi ampliada em 10% em relação à proposta inicial de 60 × 80. Protótipos da composição poderão justificar ajustes posteriores.
- Um personagem novo precisa incluir arte principal para todos os sete estágios; formas alternativas podem compor ramificações nos três níveis evolutivos finais.
- Sprites, quadros de animação e variações de cor ficam nos diretórios `assets/`.
- Cada forma referenciada no manifesto deve ter sua arte principal; animações e paletas alternativas são opcionais quando não forem usadas.
- A moldura do widget, os ribbons superiores/inferiores e os ribbons laterais opcionais não pertencem ao pacote do personagem; são recursos de layout/tema separados. O canvas do personagem permanece independente dessas áreas.
- O pacote não deve depender de URLs, arquivos locais externos ou código executável.

## Regras de validação

O comando **Validar personagem** usa o serviço [`CharacterPackageValidator`](../src/BitBuddy.Editor/Content/CharacterPackageValidator.cs) para validar a estrutura v1:

- JSON válido, versão suportada e rejeição de propriedades desconhecidas;
- IDs de família, formas e caminhos no formato estável esperado, sem repetições;
- sete estágios, crescimento compartilhado, um caminho padrão e sequências evolutivas completas e ordenadas;
- referências de ovo, caminhos e condições apontando para formas válidas, idades não decrescentes e prioridades condicionais únicas;
- nove gatilhos de saúde cobrindo os indicadores definidos, progressão em três estágios e medicamentos exclusivos com referências consistentes;
- caminhos de recurso relativos e seguros, com cada arte referenciada presente e não vazia dentro do ZIP;
- cada arte como imagem estática decodificável de **66 × 80 pixels**, com no máximo **4 MB descomprimidos**;
- ausência de nomes de entrada duplicados, caminhos absolutos ou segmentos de travessia no ZIP.

O validador decodifica a imagem com os codecs WPF disponíveis, rejeita animações embutidas no arquivo e limita o tamanho para manter a inspeção previsível. Não executa scripts nem busca recursos externos. O JSON Schema não é executado pelo serviço C# nesta etapa; as regras cruzadas de saúde e evolução são conferidas por código e o exemplo é validado separadamente contra o schema. Validação de animações/paletas, demais domínios de jogo e integração com os fluxos do editor permanecem pendentes. Erros identificam o campo ou recurso problemático.

## Evolução do formato

`schemaVersion` é um inteiro e identifica um contrato imutável. A versão atual é um rascunho v1, ainda não publicado como formato final; seus campos podem ser ajustados enquanto os demais grupos do manifesto são definidos. Antes do primeiro pacote final, o schema, exemplos e validação devem ser atualizados em conjunto.

Depois de publicada uma versão:

1. Cada mudança estrutural no contrato cria uma nova versão inteira e um novo arquivo `character-vN.schema.json`; versões publicadas não são alteradas retroativamente.
2. O importador seleciona o schema pelo `schemaVersion`. Versões desconhecidas ou mais novas que o aplicativo não suporta são rejeitadas com erro explícito; não são tratadas como a versão mais recente.
3. Uma migração entre versões é explícita, determinística e encadeada (`v1` → `v2` → `v3`). Ela preserva IDs, referências e dados existentes; só aplica valores padrão quando forem semanticamente seguros. Caso contrário, interrompe a migração e informa o dado que exige decisão.
4. Exportar sempre produz a versão mais nova suportada pelo editor. A versão de `library.json` do `.bbpack` é independente e nunca determina a versão do `character.json`.

O JSON Schema verifica tipos, campos, faixas, estágios, caminhos de arquivo seguros e a presença de exatamente um caminho padrão. O validador C# complementa essas regras com referências cruzadas e inspeção do ZIP. Ainda é necessário conectar ambos aos fluxos de exportação e importação e manter schema, validador e exemplos sincronizados em cada versão.

## Exemplo conceitual

Cada uma das três famílias aquáticas iniciais terá seu próprio pacote, com identidade e categoria, as formas dos sete estágios, pelo menos um caminho completo de evolução, referências às artes e animações, peso no grupo de ovos aquáticos, preferências alimentares, qualidade da água, habitat/temperatura, atributos de treino e variações de cor compatíveis. Os nomes, a arte, os valores exatos e as condições de evolução serão definidos quando as famílias forem desenhadas e balanceadas.
