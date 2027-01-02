# ARPG Base

Protótipo de ARPG 2D em Godot 4.7.2 (.NET) com C#.

## História

A lore do jogo (mundo, atos, chefes, classes e raridades) fica em `docs/LORE.md`.

A história aparece no jogo de três jeitos, todos com textos em `data/quests.json`:

- **Diário (J):** um capítulo por ato e um epílogo. O capítulo seguinte abre quando o chefe do ato anterior cai (o epílogo, ao vencer o Normal). Cada capítulo tem quatro missões pedidas por moradores da cidade, em qualquer ordem: caçar monstros de um mapa, chegar a um mapa, derrotar elites do ato e vencer o chefe. O epílogo pede o Pesadelo, o Inferno e as Fendas 10 e 25.
- **Falas:** quatro frases abrem a história de um herói novo, cada mapa tem uma frase na primeira visita da sessão, e os dez chefes falam ao acordar e ao cair. As frases aparecem numa faixa escura com bordas coloridas na parte de baixo da tela (`StoryCaption`): azul para lugares, laranja para chefes, com o nome dele, e dourado para a narração e as missões. A faixa entra devagar, subindo um pouco, fica de 3,5 a 11 segundos conforme o tamanho do texto e some aos poucos. A fala de um chefe tira a frase do lugar para não atrasar. A opção **Mostrar as falas da história**, em Configurações, desliga as falas; o aviso de missão cumprida continua.
- **Moradores:** os dez que pedem missões ficam dos dois lados da rua, dois em cada cidade (`Villager`). Ao chegar perto, falam uma frase, que muda quando todas as missões deles foram recebidas; **F** ou clique abre o Diário no capítulo. Um **!** sobre a cabeça mostra que há recompensa a receber. São desenhados em pixels por `VillagerArt`, a partir das partes (corpo, cabelo, capuz, ferramenta) e cores de `data/villagers.json`: arte original do projeto.
- **Pedras da memória:** cada um dos 20 mapas de caça tem uma pedra com um trecho do passado (`MemoryStone`), num canto longe da entrada. **F** ou clique lê uma vez, e o texto fica no Diário, no capítulo do ato, com a contagem do que falta. Juntas, contam quem partiu a forja. Não dão prêmio. Textos em `data/memories.json`; o save guarda `FoundMemoryIds`. Fendas não têm pedras, e no co-op cada um acha a sua.
- **Rastreador:** um quadro embaixo do minimapa mostra a missão atual, a contagem, a barra de progresso e o que fazer agora, conforme o lugar onde o herói está (`QuestTrackerView`), além das recompensas a receber. Com o mapa da área aberto (Tab), ele mostra também o objetivo completo, até três outras missões ativas e os contratos da semana. As missões ficam ativas sozinhas quando o capítulo abre. A atual é a primeira que falta, ou a que o jogador escolher em **Seguir** no Diário (`FollowedQuestId` no save).
- **Roteiro:** o Diário lista os passos de cada missão, com ✓ nos feitos e » no próximo. Passos e conselhos são calculados por `QuestGuide` a partir dos mapas, então missão nova não precisa de texto extra. O caminho atual ganha um anel dourado no minimapa e no mapa da área, ou uma seta na borda quando está longe (saída, waypoint, morador ou portal das Fendas), e o destino aparece como **Missão** no mapa do mundo (`ObjectiveMarker`).

As missões são **opcionais**: mapas, chefes, cidades, dificuldades e Fendas abrem só pelo avanço no mundo, e um teste confere isso abrindo tudo sem nenhuma missão feita. Quem não quer vê-las desliga **Mostrar as missões na tela e no mapa** em Configurações; elas continuam contando no Diário.

A recompensa (XP, ouro e, em parte das missões, essências) é recebida no botão **Receber** do Diário, ou em **Receber tudo** quando há mais de uma, uma vez por personagem. O XP das quatro missões de um ato fica perto de um quarto do que o ato exige em níveis, para ajudar sem obrigar. A missão de elites de cada ato, o Pesadelo e o Inferno dão também um equipamento que a classe pode usar, para o espaço vazio ou a peça mais fraca do herói (`QuestSupplier`): Raro nos Atos 1 e 2 e Lendário do Ato 3 em diante, no nível definido em `equipment`, em `data/quests.json`. Ela nasce na ação `ClaimQuest`; no online, o servidor confere e guarda quais já foram pagas (`ClaimedQuestIds`). A contagem de monstros vem do cliente, como nos contratos. Saves antigos abrem com as contagens de monstros zeradas, mas mapas alcançados, chefes, dificuldades e Fendas já vencidos contam na hora. Abates valem em qualquer dificuldade, e não contam nas Fendas nem no Campo de Testes.

## Requisitos

- Godot 4.7.2, versão **.NET**
- .NET SDK 10

## Rodar

Importe `project.godot` no Godot e pressione F5.

O GitHub compila cada Pull Request e a `main`, e falha se houver erro ou aviso (`.github/workflows/build.yml`).

## Launcher e atualização automática

Quem só joga baixa o launcher uma vez: <https://github.com/LuizFelipe99/arpg_project/releases/latest/download/ArpgLauncher.exe>. Ele instala o jogo, procura versão nova ao abrir e ao clicar em **Jogar**, e se atualiza sozinho. Não precisa de Godot, .NET nem conta no GitHub.

**Publicar é fazer o merge.** A cada merge na `main` (menos os que só mudam `.md` ou `docs/`), `.github/workflows/release.yml` exporta o jogo, compila o launcher e publica a versão `0.1.N` nas Releases do GitHub, em poucos minutos. A versão aparece no launcher e no canto da tela de personagens; pelo editor, aparece "Versão de desenvolvimento".

- **O que é baixado:** só o que mudou, em geral de 1 a 3 MB. `tools/release/create_release.py` separa o jogo em dois pacotes, `game` (`.pck` e `ArpgBase.dll`, cerca de 92 MB) e `runtime` (motor e .NET, cerca de 75 MB), e publica cada um inteiro (`.zip`) e em blocos (`.blocks`, com a lista em `.index.json`). O `manifest.json` lista o hash de cada arquivo. Se algum for diferente ou faltar, o launcher divide o arquivo instalado nos mesmos blocos, reaproveita os iguais, baixa só os outros e confere o resultado. Vale a partir de qualquer versão instalada e também repara instalação quebrada. Se os blocos não servirem, ele baixa o pacote inteiro.
- **Corte dos blocos:** a conta está em `tools/release/content_blocks.py` e em `launcher/ArpgLauncher.Core/ContentSplitter.cs` e precisa ser igual nos dois; `launcher/ArpgLauncher.Tests` confere. Se ela mudar, os launchers antigos baixam mais até se atualizarem.
- **Jogo aberto:** o launcher só recusa instalar se o jogo da pasta da instalação estiver aberto (`RunningProgram`). O arquivo do launcher pode ter qualquer nome.
- **Pastas:** o jogo fica em `%LOCALAPPDATA%\ARPG Base\game`. Os saves continuam em `%APPDATA%\Godot\app_userdata\ARPG Base` e o launcher não mexe neles.
- **Falhas:** o download é conferido antes de trocar qualquer arquivo. Com o jogo aberto, o launcher pede para fechar. Sem internet, deixa jogar na versão instalada e avisa que ela pode ser antiga.
- **Mudou algo em `launcher/`?** Aumente `Version` em `launcher/Directory.Build.props`; sem isso, os launchers já instalados não se atualizam. Cada aumento faz todos baixarem o launcher de novo (cerca de 60 MB), então só aumente quando mudar algo nele.
- **Visual do launcher:** `MainWindow.xaml` e `Theme.xaml`. Cada Pull Request que mexe em `launcher/` gera fotos da janela no arquivo `launcher-preview`, na página do GitHub Actions.
- **Ícone e fundo:** cena 3D própria, feita por código no Blender, em `tools/art/brand`. Para gerar de novo, com `pip install bpy pillow` (a versão do Python precisa ser a que o `bpy` pede):

```powershell
python tools/art/brand/render_scene.py --scene icon --output build/icon.png --size 1400 --samples 200
python tools/art/brand/render_scene.py --scene banner --output build/banner.png --size 1300
python tools/art/brand/render_scene.py --scene panorama --output build/panorama.png --size 1080 --samples 90
python tools/art/brand/render_scene.py --scene hall --output build/hall.png --size 1080 --samples 90
python tools/art/brand/compose_brand.py --icon build/icon.png --banner build/banner.png --panorama build/panorama.png --hall build/hall.png
```

- **Versão com problema:** apague a Release dela no GitHub. A anterior vira a mais recente e o launcher volta para ela.
- O repositório precisa continuar público: o launcher baixa sem login.

## Online e offline

O jogo abre na tela de login (`scenes/Login.tscn`).

| | Offline | Online |
|---|---|---|
| Entrada | Botão **Jogar offline** | Conta com nome e senha |
| Personagens, baú e ouro | Arquivos deste computador, os mesmos de antes | Servidor da conta, abre em qualquer computador |
| Sem internet | Funciona | Não funciona |
| Sala (P) | Só com quem está offline | Só com quem está online |
| Sorteio de loot, craft, loja e trocas | No próprio jogo | No servidor |
| Mercado dos jogadores | Não tem | Na banca do mercado de qualquer cidade |

- O personagem online começa do zero: nada do offline é enviado, porque o arquivo pode ter sido editado.
- **Criar conta** pede nome de 3 a 20 letras sem acento, números ou `_`, e senha de 8 caracteres ou mais. O aviso embaixo da senha conta os caracteres enquanto a pessoa digita, e o jogo confere os dois antes de chamar o servidor (`CredentialRules`).
- **Lembrar minha conta** guarda neste computador uma sessão que vale 30 dias, nunca a senha.
- O endereço do servidor fica na tela de login. O padrão está em `data/online.json`.
- **O servidor decide:** loot, XP, essências, gemas, bancada, mercadora, Caçadora, contratos e trocas. O jogo pede e espera a resposta. Combate e movimento não esperam.
- Arrumar mochila, baú, equipamento e pontos acontece na hora no jogo e é enviado a cada segundo.
- Se o servidor cair, aparece um aviso no topo e o jogo tenta de novo a cada 4 segundos. Fechar o jogo nesse momento perde o que ainda não foi enviado, e o jogo pergunta antes.
- Cada conta joga em um lugar por vez: entrar em outro computador encerra o primeiro.

## Backend (em desenvolvimento)

API do modo online, em C# (ASP.NET Core) com PostgreSQL. As etapas estão nas issues #212 a #216.

| Pasta | Papel |
|---|---|
| `rules/ArpgBase.Rules` | Compila as regras do jogo sem abrir o Godot. Os arquivos continuam em `scripts/`: o projeto só aponta para eles, então jogo e servidor usam a mesma regra. Em `Authority` ficam as decisões do servidor, e em `Inspection`, a conferência dos saves |
| `rules/ArpgBase.Rules.Tests` | Testes das regras fora do Godot |
| `server/Arpg.Api` | API: contas, sessões e saves |
| `server/Arpg.Api.Tests` | Testes da API, com um PostgreSQL em contêiner |

**Rodar no PC** (precisa do Docker Desktop aberto), na pasta `server`:

```powershell
Copy-Item .env.example .env
docker compose up -d --build
Invoke-RestMethod http://localhost:5080/health
```

O `.env` guarda a senha do banco e nunca vai para o Git. Troque a senha antes da primeira vez que subir, usando só letras, números e hífen: ela fica gravada no banco quando ele é criado. `docker compose down` para tudo e mantém os dados; com `-v`, apaga o banco.

| Rota | O que faz |
|---|---|
| `GET /health` | Diz se a API e o banco respondem |
| `POST /accounts` | Cria a conta e já abre a sessão. Corpo: `name` e `password` |
| `POST /sessions` | Entra e devolve o `token`, que vale 30 dias |
| `GET /accounts/me` | Conta da sessão. Cabeçalho: `Authorization: Bearer <token>` |
| `DELETE /sessions/current` | Sai e invalida o token |
| `GET /saves` | Personagens, baú, moedas e ouro da conta |
| `POST /actions` | Envia as arrumações feitas no jogo e, se houver, uma ação (craft, compra, loot, troca). Vale tudo ou nada. Um pedido repetido devolve a mesma resposta sem cobrar de novo |
| `GET /market` | Anúncios à venda, em páginas. Filtros: `text`, `slot`, `rarityId`, `order` e `page` |
| `GET /chat` | Mensagens do chat global depois de `after`. Sem mensagem nova, espera até 7 s. Sem `after`, devolve as últimas 50 |
| `POST /chat` | Fala no chat global. Corpo: `text` e, para mostrar um item, `characterId` e `itemId`. Com `isTrade`, vai para o Trade. Se recusar pelo ritmo, devolve `waitSeconds` |
| `GET /market/own` | Anúncios da própria conta, com os vendidos que ainda não foram recebidos |

- **Erros** vêm com `code` (`NameTaken`, `WrongCredentials`...) para o jogo decidir a mensagem.
- **Segurança:** a senha é guardada só como hash Argon2id, e o banco guarda só o hash do token. São no máximo 10 tentativas por minuto em cada conta (`Credentials:AttemptsPerAccount`) e 30 por endereço (`Credentials:AttemptsPerMinute`). No Docker para Windows todos chegam com o mesmo endereço, por isso o limite por conta é o que segura quem tenta adivinhar uma senha.
- **Excesso de pedidos:** cada conta pode fazer 30 pedidos por segundo (`Requests:PerSecond`), com folga para rajadas. Quem passa disso espera na fila e, com a fila cheia, recebe `429`; o jogo tenta de novo sozinho e não perde a sessão. O corpo dos pedidos tem limite de 8 KB na entrada e de 8 MB em `/actions`, já descompactado.
- **Contêineres:** a API roda sem privilégios, com o disco só para leitura e 1 GB de memória. O banco fica numa rede interna do Docker, sem porta aberta e sem internet. Os registros param em 30 MB por contêiner.
- **Nada nasce no jogo:** o servidor só aceita item que ele criou, sem nenhuma alteração e em um lugar só. Ouro, Marcas, essências e gemas também precisam ter saído dele. Nível e XP enviados pelo jogo são ignorados.
- **Ordem do jogo:** o servidor recusa dificuldade ou mapa fora de ordem e pontos acima do nível. O jogo volta ao login, e a conta continua no último save válido.
- **Progresso contado no servidor:** abates das missões, nível de Fenda, chefes de Fenda e Selos do Tormento avançam no servidor, a partir do que o jogo pediu de loot (`ProgressClerk`). O valor que vem no save é ignorado.
- **Contratos com prova:** o contrato só é pago se o servidor viu os abates, baús ou chefes dele (`ContractWitness`), a partir da semana em `contractProofStartWeek`. Cada contrato é pago no máximo 12 vezes por semana na conta, e a conta cria até 20 personagens por dia: apagar e criar personagem não rende Marcas nem missões sem fim.
- **O que ainda é na confiança:** o servidor sorteia o loot, mas acredita no jogo quando ele diz que matou o monstro, que chegou a um mapa ou que gastou a chave do Tormento. Os limites por hora seguram o abuso, e isso só muda de vez com o servidor de jogo (#216).
- **Trocas:** os itens de quem confirma primeiro ficam guardados no servidor até o outro confirmar. Se a troca não acontecer, eles voltam, mesmo que o jogo tenha fechado.
- **Mercado:** o item anunciado sai da mochila e fica só no servidor, em `market_listings`. Anunciar, comprar, retirar e receber são ações de `/actions`, cada uma em uma transação que trava o anúncio: se dois compram juntos, ou o dono retira na hora da compra, só o primeiro consegue. O banco também recusa dois anúncios abertos do mesmo item. O vendedor aparece pelo nome do personagem, nunca pelo da conta.
- **Busca do mercado:** o banco tem índices só dos anúncios ainda à venda (por data, preço e nível) e um de texto (`pg_trgm`), então a busca não percorre os já vendidos.
- **Filtros do mercado:** `MarketFilter` lê e valida os filtros do pedido e monta um `jsonpath` para os atributos; os itens base viram uma lista de ids em `MarketCatalog`, a mesma classe que o jogo usa para sugerir.
- **Página do mercado:** a quantidade de anúncios vem de `pageSize`, em `data/market.json`, e vale para o jogo e para o servidor. A janela ocupa o espaço livre ao lado do inventário (`WindowAlignment.Fill`) e mostra os anúncios em duas colunas.
- **Só o que mudou:** a cada pedido o servidor grava apenas os personagens, o baú e as moedas que a ação alterou, e reaproveita as conexões do banco.
- **Envios compactados:** respostas e pedidos com mais de 1 KB vão em gzip (`TransferCompression` e `CompressedContent`). O jogo só compacta depois que o servidor avisa que aceita, no cabeçalho `X-Accepted-Encoding`, então um servidor antigo continua funcionando.
- **Loot em grupo:** os abates são enviados juntos, no máximo a cada 0,25 s, e o save só vai junto quando já está na hora dele (1 s). Item recolhido do chão é salvo em até 1 s. O jogo nunca espera a rede para desenhar o próximo quadro.
- **Ritmo:** abates, itens ou ouro demais em um minuto aparecem no registro (`docker compose logs api`). Acima de 6.000 abates ou 300 outras recompensas por minuto, muito além do que dá para jogar, o servidor recusa. Há também um teto por hora (`hourly`): 40.000 abates, 600 recompensas de chefe, 1.500 tesouros, 120 Fendas, 240 chefes de Fenda e 120 lutas do Tormento. Os limites ficam em `data/save_limits.json`.
- **Sala entre amigos:** ninguém tira item da mochila do outro. O jogo só larga um item que a própria pessoa soltou, só recebe o que ela pediu, ignora item malformado (`ItemIntegrity`) e não aceita um segundo acordo no meio da troca. Quem entra com outra versão, ou não se apresenta em 10 s, é desconectado.
- **Mudou item, bônus ou regra?** Atualize também o servidor, com `docker compose up -d --build`. Se ele ficar com as tabelas antigas, recusa os itens novos.
- **Backup:** o contêiner `backup` copia o banco ao subir e a cada 6 horas em `server/backups`, um arquivo por dia, por 14 dias. A pasta fica no mesmo computador: guarde uma cópia em outro lugar. Para restaurar, troque a data:

```powershell
docker compose stop api
docker compose exec database pg_restore -U arpg -d arpg --clean --if-exists /backups/arpg-2026-12-23.dump
docker compose start api
```

- **Acesso de outro PC:** por padrão a API só responde no próprio computador. Para um amigo na mesma VPN, ponha em `API_ADDRESS`, no `.env`, o IP do seu PC nela. A API usa HTTP sem criptografia: não abra a porta dela no roteador.
- **Regra nova que usa o Godot:** se um arquivo das pastas de regras passar a depender de uma cena, o projeto `ArpgBase.Rules` para de compilar e o GitHub avisa. `GameTables` e `GameLog` têm uma versão para o jogo e outra para o servidor.
- **Mudou uma tabela do banco?** Crie a migration em `server/Arpg.Api`: `dotnet ef migrations add NomeDaMudanca --output-dir Persistence/Migrations`. A API aplica as migrations ao abrir.

## Gerar o executável para Windows

Só para gerar na mão; os jogadores recebem pelo launcher.

A configuração fica em `export_presets.cfg` (preset **Windows Desktop**), que já inclui as tabelas de `data/*.json` no pacote. A pasta gerada, `build/windows`, fica fora do Git.

1. Só na primeira vez: no Godot, **Editor > Gerenciar modelos de exportação > Baixar e instalar** (precisa ser a mesma versão 4.7.2 .NET).
2. **Projeto > Exportar**, escolha **Windows Desktop** e clique em **Exportar projeto**. Ou, no PowerShell, na pasta do projeto, usando o executável do Godot .NET:

```powershell
godot --headless --export-release "Windows Desktop" "build/windows/ARPG Base.exe"
```

Para os amigos, mande a pasta `build/windows` inteira (o `.exe`, o `.pck` e a pasta `data_ArpgBase_windows_x86_64`). Não precisa instalar Godot nem .NET. O executável usa a mesma pasta de saves do editor, `%APPDATA%\Godot\app_userdata\ARPG Base`.

## Gerar o APK para Android

A cada merge que publica versão, `.github/workflows/release.yml` também gera o APK e põe na mesma Release. O link é sempre o mesmo: <https://github.com/LuizFelipe99/arpg_project/releases/latest/download/ARPG-Base.apk>. No celular, é preciso permitir a instalação de fonte desconhecida. Não há atualização automática: para atualizar, baixe e instale por cima, e o save continua. Só roda em aparelhos de 64 bits (`arm64-v8a`).

**Chave.** O Android só instala uma versão por cima da outra se as duas tiverem a mesma chave. Ela fica nos segredos do repositório, `ANDROID_KEYSTORE_BASE64` e `ANDROID_KEYSTORE_PASSWORD`, com o alias `arpg`, e nunca vai para o Git. Guarde uma cópia: sem ela, todos precisam desinstalar o jogo e perdem o save offline. Sem os segredos, e em Pull Requests, o APK sai com uma chave de teste, fica só nos arquivos da execução e não é publicado.

**Conferência.** Pull Request que mexe no projeto, na exportação ou em `scripts/Mobile` abre o APK em um emulador (`.github/workflows/android.yml`) e falha se o jogo fechar ou mostrar erro de script. A tela e o registro ficam nos arquivos da execução.

**No computador.** O preset **Android** já está em `export_presets.cfg`. Precisa do OpenJDK 17, do Android SDK (platform-tools, build-tools 35.0.1 e platform 35), dos modelos de exportação da 4.7.2 .NET e dos dois caminhos em **Editor > Configurações do Editor > Exportar > Android**. No Android o projeto compila para .NET 9, porque é o que o modelo do Godot aceita; no PC continua .NET 10 (`ArpgBase.csproj`).

## Controles

| Tecla | Ação |
|---|---|
| WASD | Mover |
| Botão esquerdo | Ataque básico (segurar). Um clique no primeiro quadro da barra de ações abre duas opções, **Atacar** e **Andar** (`LeftClickMenu`). Em Andar, segurar o botão leva o herói na direção do mouse, e Shift + botão esquerdo ataca parado (`LeftClickAction`) |
| Botão direito e 1 a 4 | Magias (segurar) |
| Q / E / R / G | Poções: vida, mana e duas de efeito, ou o que o jogador colocar nos espaços embaixo do boneco no inventário |
| Espaço | Esquiva com invulnerabilidade |
| T | Abrir portal para a cidade do ato: 2,5 s parado (`data/town_portal.json`); andar, atacar, usar magia, esquivar ou levar dano cancela |
| X | Trocar o conjunto de arma e escudo (1 ou 2) |
| F ou clique | Usar waypoint, portal ou caverna |
| I | Inventário |
| C | Personagem: atributos, status e magias |
| K | Personagem (a mesma janela do C) |
| M | Mapa do mundo |
| B | Bestiário: monstros já derrotados, história e fraquezas |
| Tab | Mapa da área atual, semitransparente (opacidade em Configurações). A roda do mouse aproxima ou afasta o mapa aberto, e sobre o minimapa do canto faz o mesmo com ele; o zoom fica salvo |
| P | Sala de amigos e troca de itens |
| Enter | Chat: abre o campo para escrever, e Enter de novo envia. Tab troca entre as abas **Local**, **Global** e **Trade** |
| Shift + clique em um item | Mostra no chat um item da mochila ou equipado |
| J | Diário: a história e as missões de cada ato |
| Roda do mouse | Zoom da câmera: para trás afasta, para frente aproxima |
| Alt | Mostra a faixa de cada atributo na descrição do item e os itens escondidos pelo filtro de loot |
| Esc | Fecha as janelas abertas ou abre o menu (configurações, filtro de loot, trocar personagem e sair) |

**Fechar pelo X.** Com um personagem no jogo, o X da janela e o Alt + F4 abrem a pergunta **Fechar o jogo?**, que avisa se a Fenda atual se perde ou se a sala fecha para os amigos (`ConfirmationPrompt`). O jogo não pausa enquanto ela está aberta, e Esc cancela. No login e na tela de personagens o jogo fecha direto. Encerrar pelo Gerenciador de Tarefas não passa pela pergunta.

A roda do mouse muda o zoom da câmera em passos de 10%, de 60% (mais afastado) a 120% (mais perto), com uma transição suave de 0,25 s. Ela não age com o ponteiro sobre janelas, e o zoom escolhido fica em `user://settings.json` para todos os personagens; configurações antigas começam em 100%. Com a câmera mais afastada, os saltos do Golpe Cintilante parecem menores na tela, e ele passa a mirar também os inimigos que só aparecem com o zoom afastado, sempre dentro do alcance de 280.

O botão Configurações do menu reúne volume, tela cheia e as barras sobre o herói: a de vida, ligada por padrão, e a de mana logo abaixo, desligada por padrão. As opções ficam em `user://settings.json`; saves antigos abrem com os valores padrão. No co-op, a barra de vida também aparece sobre os amigos que estão no mesmo lugar, com a mesma opção; a mana deles não aparece. A vida vai junto com o movimento, 20 vezes por segundo (`TownPresence`), então `ProtocolVersion` subiu para 18.

**Visual da interface.** Janelas, botões, espaços de item, barras e quadros são peças de pedra, ferro, ouro e osso modeladas em 3D por código no Blender, com 3 pixels por ponto da tela, então ficam nítidos em qualquer resolução. As texturas ficam em `assets/ui/crypt` e quase tudo é montado em `assets/ui/theme.tres`. Em `scripts/Interface/Theming`: `CryptStyleBox` desenha a moldura sem esticar os cantos, `GlossStyleBox` pinta o enchimento das barras, `CryptStyles` entrega as peças prontas para o código (cartão, botão ativo, barra), `SlotStyles` desenha os espaços de item com o brilho da raridade e `InterfacePalette` guarda as cores. Uma janela nova usa a variação `GameWindow`, o botão principal da tela usa `PrimaryButton`, o de fechar usa `CloseButton` e os títulos de seção usam `SectionTitle`. Dourado fica para títulos e o que está ativo; vermelho, para o botão principal e a aba aberta. O launcher, o login e a tela de carregamento usam a mesma cena do portal, em tons de brasa, e o launcher usa as mesmas peças de `assets/ui/crypt` (`StoneFrame`). Para gerar as peças de novo:

```
python tools/art/ui/crypt/render_crypt.py --output build/crypt --samples 110 --density 5
python tools/art/ui/crypt/compose_crypt.py --renders build/crypt --helmet build/icon.png
```

**Tela de carregamento.** Toda troca de tela passa por `GameSession.OpenScene`, que abre a `LoadingScreen`: o elmo no portal, com o anel acendendo conforme carrega e o nome da etapa embaixo. O arquivo da cena carrega em segundo plano, e `Game` se monta em etapas (`LoadInStages`), parado e escondido até terminar. Uma cena que demora para montar implementa `ILoadingScene`.

**Tamanho da interface.** O jogo é desenhado sobre uma área lógica de 1280x720 e esticado até o monitor, então em 1920x1080 tudo cresceria 50%. A opção **Tamanho da interface**, em Configurações, reduz isso: **Compacta** (80%, padrão), **Média** (90%) e **Grande** (100%). Vale na hora, para o HUD e todas as janelas, com o texto redesenhado no tamanho certo. O mundo não muda de tamanho: a `PlayerCamera` compensa a escala no zoom. Em janelas de 1280x720 não há o que reduzir, e a interface nunca fica menor que esse desenho original. A conta fica em `InterfaceScale`.

**Tamanho das janelas.** Cada janela cresce até 30% para ocupar o espaço livre, com texto, ícones e botões juntos (`WindowLayout`). `WindowSpace` diz qual é esse espaço: a janela não cobre a barra de magias, e as centrais também deixam livres a vida, o minimapa e as missões. Se a tela for pequena demais para isso, a janela usa a tela toda. O tamanho é escolhido ao abrir e só diminui se o conteúdo crescer, para não mudar a cada clique. As letras são desenhadas já no tamanho ampliado (`InterfaceFonts.Sharpen`).

**HUD enxuto.** Na tela ficam só o necessário para jogar: a missão atual em poucas linhas e a contagem dos contratos. Com o mapa da área aberto (**Tab**), o rastreador mostra o objetivo completo, as outras missões e os três contratos. A lista de teclas no canto aparece até o nível 10 e, depois, fica no menu (Esc).

**Mostrar FPS no canto da tela** (desligado por padrão) mostra no canto de baixo à direita os quadros por segundo e o tempo de cada quadro, atualizados 4 vezes por segundo (`FrameRateCounter`). A cor é verde a partir de 55 FPS, amarela a partir de 30 e vermelha abaixo disso.

No canto superior esquerdo fica a moldura do herói (`PlayerFrame`): retrato numa moldura escura com pontas, nome da classe em vermelho, barra de vida vermelha e de mana azul com o valor atual / máximo escrito dentro, uma faixa fina de experiência e, embaixo do retrato, um escudo com o nível. A arte é desenhada por código em pixels grandes (`PlayerFrameArt`), sem brilho nem piscar. Tamanhos, posição, escala dos pixels e tamanhos de fonte ficam em `data/hud_frame.json`. Ao lado do escudo há um losango com o nível de Paragon, que aparece a partir do nível 100 (`showsParagon` em `data/hud_frame.json`). Nesse ponto, a faixa de experiência passa a mostrar a experiência de Paragon.

**Quadros do grupo.** Na sala (P), cada amigo ganha um quadro menor embaixo do quadro do herói (`GroupFrameList` e `GroupMemberFrame`): retrato, nome, nível, vida com o valor atual / máximo e uma faixa de mana. Se ele estiver em outro mapa, o quadro fica apagado com "Em outro lugar", e a vida continua atualizando; se morrer, aparece "Caído". O quadro some quando ele sai da sala. Tamanhos e posição ficam em `data/hud_group_frame.json`. A vida e a mana vão para todos da sala 10 vezes por segundo (`MemberVitalsChannel`), então `ProtocolVersion` subiu para 30.

**Sem clarões nem efeitos de área** fica ligado por padrão, inclusive em configurações antigas, porque muitos clarões seguidos causam tontura e enjoo. Com ele ligado, as explosões da queima e os discos de explosão das magias não são desenhados. No lugar deles, cada magia mostra uma onda suave, uma vez por conjuração e nunca por golpe: ela surge aos poucos, fica mais transparente, se junta a outra que nasça no mesmo lugar, e há no máximo 3 ao mesmo tempo (`CombatEffects.ShowWave`). A tela não fica mais vermelha ao levar dano, e os inimigos atingidos não piscam. Os cortes do ataque continuam, limitados por `FlashLimiter` (3 fortes por segundo, os outros fracos, nunca empilhados no mesmo lugar e no máximo 6 ao mesmo tempo), os raios ficam mais transparentes, as faíscas caem pela metade (até 350 na tela), e as áreas que ficam no chão, como auras e círculos, continuam visíveis. Os avisos dos perigos dos chefes nunca são escondidos. Desligado, tudo volta a ser como antes.

O controle **Brilho das magias**, de 0% a 100% (padrão 100%), é o meio-termo: em vez de esconder efeitos, ele deixa mais fracos e mais escuros todos os efeitos de ataques e magias do jogador: projéteis, explosões, ondas e impactos, áreas que ficam no chão (fogo, auras, círculos, chuvas), raios, cortes, rastros, o brilho e o círculo mágico do herói e faíscas. A mudança vale na hora, sem reiniciar. Com 0%, as magias continuam aparecendo de leve (20% de opacidade e 55% do brilho), para o jogador saber onde estão. Como a cor também escurece, efeitos que somam luz somam menos, e fogo empilhado não estoura a tela de branco. Os avisos dos perigos dos chefes, os inimigos, os lacaios invocados, os itens no chão, os números de dano, as barras de vida e a interface nunca mudam. No co-op, cada jogador usa a própria configuração para as magias de todos na tela dele. Funciona junto com **Sem clarões nem efeitos de área**. O valor fica em `GameSettings` e em `user://settings.json`; configurações antigas abrem em 100%. Os mínimos ficam em `data/spell_brightness.json`, a conta em `SpellBrightnessRules`, e `SpellVisuals` aplica a cor aos efeitos (um `CombatEffects` só para magias e o grupo `spell_visuals`).

**Visual aprimorado.** A chave **Visual aprimorado (luz, impacto e movimento)**, nas Configurações, vem ligada e pode ser desligada na hora. Ela controla:

- **Luz em HDR (só no PC):** `SceneGrade` liga o HDR 2D e uma curva de tons única para todos os mapas, com sombras levemente frias e luzes quentes. Só o que brilha de verdade (magias, lava, tochas, portais, itens no chão e ataques de chefe) ganha halo. A interface fica de fora. Os números estão em `data/visuals.json`.
- **Luz das magias:** os impactos iluminam o chão e os personagens por um instante (`SpellLights`), até 6 luzes no PC e 2 no celular.
- **Impacto:** faíscas na direção do golpe, recuo do corpo atingido, corpo empurrado ao morrer e número do crítico com um salto curto. Sem tremor de câmera.
- **Movimento:** `BodyMotion` dá a monstros, chefes e invocações inclinação ao correr, respiração, virada suave e avanço no ataque. O herói ganha inclinação e pouso com mola (`Spring`).

Com **Sem clarões** ligado, halo e luzes caem para os valores `calm`. Item que deve brilhar se registra em `Emissive`.

**Dano abreviado.** **Abreviar o dano na tela**, em Configurações, vem ligado: a partir de 10.000, os números que sobem dos monstros aparecem como 10k, 12,5k, 250k, 1M e 2,5M (`DamageText`), arredondados para baixo. Muda só o texto, nunca o dano. O DPS da ficha, a descrição das magias e o boneco de treino continuam com o valor completo.

## Celular

O jogo do celular é o mesmo projeto do PC, com o mesmo save, as mesmas regras e a mesma `main`. O que é só do celular fica em `scripts/Mobile` e só é criado quando `MobilePlatform.IsActive` é verdadeiro. No PC nada disso é carregado, e no celular a barra de ações e as dicas de tecla do PC não aparecem. Mudança de celular em outra pasta passa por essa mesma pergunta.

Para ver a versão de celular no PC, com o mouse no lugar do dedo:

```powershell
godot --path . -- --celular
```

| Toque | Ação |
|---|---|
| Arrastar no lado esquerdo | Mover. O analógico nasce onde o dedo encosta |
| Botão da arma | Ataque básico (segurar) |
| Botões 1 a 5 | Magias (segurar). Sem arrastar, a mira vai no inimigo mais perto; arrastando o dedo, a mira segue o dedo. Vale também para o ataque |
| Poções, esquiva e **Usar** | Um toque. **Usar** faz o papel da tecla F. Tocar no vendedor, no portal ou no item do chão também funciona |
| **Bolsa** e **Menu** | Inventário e as outras janelas: personagem, diário, mapas, sala, chat, portal, trocar armas e opções |
| Item | O primeiro toque mostra a descrição, o segundo equipa ou usa, e segurar abre as opções (travar, jogar no chão, mostrar no chat) |
| Magia, Paragon e aprimoramento | O primeiro toque mostra a descrição, o segundo investe. Para pôr uma magia em um botão, toque nela e escolha o número embaixo da árvore |
| Voltar do Android | O mesmo que Esc |

O jogo fica deitado, limitado a 60 FPS, com a interface no tamanho grande e o clima desligado por padrão. Ao sair do aplicativo, o personagem é salvo. Os botões ficam em `TouchControls`, que escreve em `TouchIntent`; `TouchCommandSource` transforma isso no mesmo `PlayerCommand` do teclado, então o herói não sabe de onde veio o comando.

Os primeiros testes em um aparelho de verdade passaram. Ainda falta: afastar os botões do recorte da câmera e aumentar os espaços de item das janelas.

## Progressão

A cidade leva, pelo waypoint, a qualquer área já desbloqueada. Para desbloquear a próxima, encontre a saída do mapa atual e chegue ao waypoint do mapa seguinte. Cada ato tem quatro mapas de caça, e a saída do quarto é uma caverna com o chefe do ato. Derrotá-lo libera na hora o waypoint da cidade do próximo ato, já salvo, e abre o portal que leva até ao lado dele. Saves antigos de quem chegou à cidade sem tocar no waypoint voltam a tê-la liberada ao abrir.

O quarto mapa de cada ato fica entre o terceiro e o covil do chefe, um nível acima do terceiro, com mais grupos e os monstros do ato misturados: **Minas da Pedra Rubra** (ato 1, nível 8, terra vermelha com brasas, rochas, ossos e fogueiras), **Gruta das Marés** (ato 2, nível 18, lodo esverdeado com cristais, rochas com musgo e conchas), **Cavernas de Cristal** (ato 3, nível 28, pedra azul-escura com cristais e estilhaços de gelo) e **Caldeira de Obsidiana** (ato 4, nível 38, pedra escura com brasas e lagos de lava). Ao abrir um save antigo, os mapas que ficam antes de qualquer mapa já liberado são liberados também (`WorldProgress.RecoverSkippedZones`), em cada dificuldade: quem já chegou ao covil do ato 1, por exemplo, ganha as Minas da Pedra Rubra liberadas. As Fendas também sorteiam os mapas novos.

O ato 4 parte do Bastião das Brasas e tem quatro mapas de fogo: Campos de Cinza (nível 31), Rio de Lava (34), Forja Submersa em Magma (37) e Caldeira de Obsidiana (38), com Esqueleto em Brasa, Cão de Cinzas, Espectro de Cinzas e Golem de Magma. A saída da Caldeira leva ao **Coração da Forja** (nível 40), arena de Vulkhar, o Coração da Forja: investida, chuva de meteoros e orbes; na metade da vida ele se protege com quatro Núcleos de Magma que precisam ser destruídos e, na fase final, abre com o Cataclismo e passa a usá-lo entre os outros ataques (`ForgePattern`). A saída da arena leva ao ato 5. Esses monstros reaproveitam sprites de outros atos com outra cor, pelo campo `tintHex` de `data/enemies.json`.

O **ato 5** é o ato das trevas: chão escuro, luz roxa e poças de sombra líquida. Parte do **Santuário da Última Luz** e tem quatro mapas:

| Mapa | Nível no Normal | Cenário | Especialidade |
|---|---|---|---|
| Bosque sem Aurora | 41 | Mata escura, árvores secas e cogumelos | Armadura e cinto |
| Necrópole do Eclipse | 44 | Lajotas, túmulos e lápides | Escudo e elmo |
| Abismo Violeta | 47 | Cristais e rios de sombra líquida | Arma |
| Catedral sem Sol | 48 | Tijolos, túmulos e cristais | Anel e amuleto |

Os monstros são a Sombra Rastejante, o Cão da Noite, o Acólito do Vazio (atira de longe) e o Colosso Umbral (explode ao morrer). Resistem a Morte e são fracos a Fogo ou Raio. A Catedral leva ao **Trono do Eclipse** (nível 50), arena de **Umbrael, o Eclipse Eterno** (`EclipsePattern`), descrito em "Chefes dos atos".

Umbrael é o último chefe: vencê-lo libera a próxima dificuldade, e a saída da arena volta para o Santuário. Saves que já tinham vencido uma dificuldade continuam com ela vencida e abrem com o Santuário liberado nela. O ato 5 não tem mecânica de mapa nova; as mecânicas já liberadas aparecem nele. O Eclipse é um perigo novo na rede, então `ProtocolVersion` subiu para 20.

### Itens únicos de chefe

Cada chefe dos atos tem 3 itens **Únicos** (cor verde-água: Elementalista, Viking e Duelista), e cada chefe da Fenda tem 3, um por família (Mago, Guerreiro e Arqueiro), em `data/uniques.json`. Com eles, todas as 9 especializações têm pelo menos um único. Cada um cada um usa um item base de `items.json` e tem um efeito que muda uma habilidade (aplica um caminho de aprimoramento e um bônus, como a Bola de Fogo do Cajado de Ignaroth deixando o chão em chamas). O efeito aparece em destaque na descrição e entra no dano, na descrição da magia e no DPS, porque passa por `CharacterSkills.CreateProfile`; o caminho do Único se soma aos caminhos ativos da magia, mesmo que ela já tenha dois, e se for o mesmo caminho os valores somam. O Único não é o maior em números (esse papel continua do Profano), não é forjado nem usado para forjar, não aparece na mercadora nem no Vender tudo, e cai com o nível do chefe, então vem mais forte no Pesadelo e no Inferno.

Chance de 22% por chefe derrotado, com o aviso "Item único!" sobre o item. Ele cai **sem identificar**: o ícone fica escuro com um "?" e a descrição mostra só o nome, o nível e a classe. Na mochila, o botão direito identifica de graça (ação `IdentifyItem`), e é nessa hora que os bônus, os valores e os encaixes são sorteados; no modo online, pelo servidor. Antes disso o item não tem atributo nenhum guardado (`ItemInstance.IsUnidentified`), então ninguém consegue espiar, e ele não pode ser equipado nem receber essência ou gema, mas pode ir para o baú, a troca e o mercado. Os únicos que já existiam continuam identificados, e o que a mercadora troca por fragmentos já vem identificado. Cada vitória também dá fragmentos daquele chefe (1 no Normal, 2 no Pesadelo e 3 no Inferno), guardados no personagem; com 8, a mercadora troca por um único daquele chefe da sua especialização ou, se ela não tiver nenhum, da sua família. O mapa do mundo lista os únicos encontrados de cada chefe dos atos e quantos faltam, e a aba Chefes da Fenda lista os de cada chefe da Fenda com o efeito, com "???" nos que você ainda não encontrou. A descrição do item diz de qual chefe ele é exclusivo.

Cada único tem uma frase de história no fim da descrição, no campo `lore` de `data/uniques.json`.

**Atributos únicos.** Além do efeito na magia, todo Único tem um atributo que não existe em nenhum outro item e muda o jeito de jogar: Frenesi (dano por abate), Crescendo (a cada 3 magias, a próxima vem mais forte), Revide (dano ao apanhar), Impulso (dano depois da esquiva), Pacto de Sangue (magias custam vida) e outros sete. Os Únicos que você já tem ganham o atributo sozinhos: ele vem da tabela, não do save. As regras ficam em `scripts/Players/Powers`: `ItemPowers` ouve golpes, abates, magias, esquivas e ferimentos do dono, e cada tipo é uma classe pequena. Os que acumulam aparecem como barra embaixo do quadro do personagem. Como o Estilo de cada classe, eles entram no dano real e não no DPS mostrado, porque dependem do momento.

**Heroicos.** Raridade roxa, acima do Único: 5 bônus entre 60% e 100% do máximo, até 3 encaixes, **dois** efeitos em magias diferentes e **dois** atributos únicos. São 18, dois por especialização. Caem só na luta com o chefe, sem identificar, a partir do Pesadelo (3%, e 6% no Inferno e nas Fendas; `heroicDropChances`). O bônus de chance das Fendas e do Tormento também vale, em um quarto (`heroicBonusRatio`). Fragmentos continuam dando só Únicos. O Profano segue com os maiores números. A lista completa está em `docs/ITENS.md`.

Para criar um: acrescente a linha em `data/uniques.json` com `isHeroic`, `effect`, `secondEffect` e `powers`.

Únicos dos chefes da Fenda:

| Chefe | Mago | Guerreiro | Arqueiro |
|---|---|---|---|
| Gorrak | Cajado do Abalo (Ceifador): Chuva de Almas colossal | Elmo de Gorrak (Guardião): Investida do Escudo solta estilhaços | Arco Sísmico (Saraivada): Armadilha de Estacas atordoa |
| Vexara | Varinha da Tecelã (Ceifador): Abismo puxa os inimigos | Rapieira do Vazio (Duelista): Investida corta duas vezes | Arco das Cópias (Atirador): Flecha Perfurante volta |
| Morvhal | Cajado do Arauto (Necromante): Nuvem Pestilenta persegue | Machado da Peste (Viking): Redemoinho dispara machados | Arco Pestilento (Peçonha): Veneno Saltitante se divide |
| Kael'thar | Amuleto das Engrenagens (Necromante): esqueletos mais rápidos | Espada do Segundo Tique (Viking): Salto Esmagador repete | Arco do Relojoeiro (Atirador): Disparo Final dispara mais duas vezes |

Eles somam de 15% (Gorrak) a 20% (Kael'thar) de dano à magia. No DPS estimado, ficam na mesma faixa do Coração Forjado, o único mais forte dos atos.

### Itens de build e progressão

A lista completa de atributos, bônus, builds e degraus está em `docs/ITENS.md`.

**Afinidade das peças.** Cada peça tem um papel, e só recebe bônus que combinam com ele: velocidade de movimento sai em botas e calça, dano não sai em botas, armadura nem calça, e arma não recebe mana. Item Raro ou melhor sempre traz pelo menos um bônus da afinidade da peça (`signatureStats` em `data/slot_affinities.json`), no drop, na forja e na Essência do Caos, para nenhum Caos ser perdido por completo. A descrição do item mostra a afinidade (com Alt, também o que ela significa), e a bancada marca esses bônus com ★. `LootGenerator` aplica a garantia só no último sorteio, quando nenhum saiu antes. Itens antigos mantêm os bônus que já tinham.

**Itens de build** são versões das peças de `items.json` voltadas a uma das 11 builds (por exemplo, Cajado de Gelo **da Geada**). Metade dos bônus, arredondada para cima (`focusedAffixRatio`), sai dos `focusStats` da build; os outros são sorteados, sem bônus de outro elemento nem a velocidade que a classe não usa. As faixas são as mesmas dos itens normais: a vantagem é a combinação. Eles ficam em `data/builds.json` e são montados em `GameCatalog`, como os Únicos. Forja, essências, gemas, baú e troca funcionam neles; a mercadora e o Baú do Caçador não os oferecem.

- **Mundo:** do nível 11 em diante, um item Raro ou melhor tem 20% de chance de virar a versão de build, quando a peça sorteada tem uma.
- **Chefes:** cada chefe solta, além do drop normal, um item das builds dele: 35% nos atos, 60% nas Fendas e 100% em Nyxhar. O mapa do mundo e a aba Chefes da Fenda mostram as builds de cada um.

**Armas de um elemento** não sorteiam mais dano de outro elemento.

**Conjuntos.** As peças da mesma build formam um conjunto, com bônus em 2, 4 e 6 peças: o primeiro dá um atributo, o segundo fortalece uma magia e o terceiro muda como ela funciona (o Redemoinho do Viking puxa os inimigos e explode no fim). A descrição do item mostra quantas peças estão equipadas e acende os bônus ativos. As regras ficam em `EquippedSets`, e os efeitos nas magias usam o mesmo caminho dos Únicos (`FindEquipmentEffects` em `Character`). A tabela dos 11 conjuntos está em `docs/ITENS.md`.

**Tiers dos bônus.** Cada bônus sorteado tem um tier, de T1 a T5, mostrado ao lado dele na descrição e na bancada; quanto maior, melhor. O nível do item limita o tier: T1 desde o nível 1, T2 no 15, T3 no 30, T4 no 45 e T5 no 60, com chance menor a cada degrau (`data/affix_tiers.json`; um T6 novo é só mais uma linha). A faixa do bônus naquele nível de item é dividida em partes iguais entre os tiers liberados, e o sorteio escolhe o tier e depois o valor dentro da parte dele (`AffixTierTable`). Drop, mercadora, forja e essências passam pela mesma regra, em `LootGenerator.RollStat`. O tier não fica salvo: ele é lido do valor, do nível e da raridade, então itens antigos também mostram o seu, sem mudar de valor. O atributo base e os bônus de valor fixo não têm tier.

**Progressão dos itens.** Bônus em porcentagem de poder começam em 40% da faixa no nível 1 e chegam à faixa cheia no nível 60 (`fullPowerLevel` de cada bônus). Projéteis, recarga, níveis de magia e ignorar resistência têm nível mínimo (`minimumItemLevel` em `data/affixes.json`). Lendário e Profano ganham peso com o nível (`minimumItemLevel` e `fullWeightLevel` em `data/rarities.json`). Itens de saves antigos mantêm os valores que já tinham.

**Degraus do Normal.** `progressionSteps` em `data/difficulties.json` dá mais vida e dano aos monstros comuns nos níveis 10, 20 e 30, para cada ato pedir equipamento novo. Não vale para chefes nem para Pesadelo e Inferno.

Cada mapa de caça tem uma **especialidade**: um ou dois tipos de equipamento que caem 3 vezes mais (por exemplo, anéis e amuletos na Cripta, armas no Rio de Lava). Os outros tipos continuam caindo, com chance menor. O mapa do mundo mostra a especialidade ao passar o mouse sobre o mapa. Fica em `specialty` de `data/zones.json`; mapa novo só precisa da linha.

**Lava.** Uma zona pode ter `liquid` em `data/zones.json` (textura, cor do brilho, quantidade de lagos e de rios e largura dos rios). No ato 4, os Campos de Cinza têm poças de lava, o Rio de Lava tem rios que cortam o mapa e lagos, a Forja tem canais e poças, o Bastião das Brasas tem as piscinas de lava da praça e o Coração da Forja tem um fosso de lava em volta da arena, com passagem na entrada e na saída. A lava fica em `ZoneLayout.LiquidCells`: ninguém anda nela (jogadores e monstros colidem na camada de física 5, e o caminho dos monstros evita), mas projéteis e magias passam por cima. Os lagos e rios ficam longe do centro das clareiras, e `LiquidPlanner` abre pontes onde um rio separaria clareiras que antes eram ligadas, sempre pelo menor trecho de lava. `LiquidPainter` desenha a borda de rocha conforme os vizinhos, com três variações do miolo, sem sombra do ambiente e com algumas luzes de brilho. O ato 5 usa a mesma regra com sombra líquida (`umbral_liquid.png`).

Os mapas de caça são abertos: clareiras largas, de bordas irregulares, ligadas por trilhas largas e curvas, com algumas moitas ou rochas no meio. A entrada e a saída ficam nas duas clareiras mais distantes entre si pelo caminho a pé, e o waypoint fica perto da entrada. Os grupos de monstros ficam longe da entrada. A geração fica em `OpenFieldLayoutGenerator`. Para um mapa com cara de masmorra, com salas e corredores estreitos, basta colocar `"layout": "Dungeon"` no mapa em `data/zones.json`; ele passa a usar o `HuntLayoutGenerator` antigo. Cidades e covis de chefe não mudam.

**Clima.** Cada mapa tem um clima leve, desenhado por código em `WeatherLayer`: folhas na vila e no bosque, poeira nas catacumbas e minas, brasas nas áreas de fogo, maresia no porto e na praia, vaga-lumes no pântano, bolhas nas áreas submersas, neve e cristais no ato 3, cinzas no ato 4 e centelhas roxas no ato 5. São pontos pequenos e lentos, presos ao mundo e não à tela, sem somar luz, para não incomodar quem sente enjoo. Fendas não têm clima. Dá para desligar em Configurações, em **Clima nos mapas**. Quantidade, cores, velocidade e mapas ficam em `data/weathers.json`.

### Mecânicas de mapa

Derrotar o chefe de um ato libera uma mecânica nova, com um aviso que diz o que ela é e onde está. Antes disso ela não aparece. Depois, ela aparece em todas as visitas a um mapa fixo do ato seguinte, uma vez por visita, num grupo de monstros sorteado na metade do mapa mais longe da entrada e do waypoint, para que sair e entrar não valha mais do que jogar o mapa. O mapa-múndi marca o mapa com um losango da cor da mecânica, e o texto do mapa diz o nome dela. O minimapa e o mapa da área (Tab) mostram a mecânica com um losango da cor dela desde a entrada no mapa, mesmo na parte ainda não explorada, e o losango some quando ela termina. O portal do guardião da Fenda também aparece neles, na cor da Fenda. Nenhuma bloqueia o caminho.

| Ato | Mecânica | Onde | Como funciona |
|---|---|---|---|
| 1 | Strongbox | Mapa 2 do ato 2 | Um armário de ferro com raridade sorteada (veja abaixo). Abrir (F ou clique) chama ondas de monstros do mapa, que saem de dentro do Strongbox: a cada onda ele treme, solta poeira e estilhaços, e os monstros aparecem colados a ele, espalhados em volta, entre 0,4 e 1,3 bloco de distância (`emergeRadiusMinimum` e `emergeRadiusMaximum` em `guardedChest`). Vencer a última solta o tesouro |
| 2 | Altar | Mapa 2 do ato 3 | Mostra um bônus e um risco sorteados entre os de `altar.offers`. Aceitar (F ou clique) dá os dois por 60 segundos, como uma poção de efeito: um anel azul e um vermelho em volta do herói. Embaixo da moldura do herói aparece um ícone para cada efeito, com o tempo que falta: moldura azul e seta para cima no bônus, moldura vermelha e seta para baixo no risco (`ActiveEffectIconBar`). Passar o mouse num ícone mostra o nome do altar e a lista do bônus e do risco. O ícone de cada efeito fica em `iconPath`, em `altar.offers`; os ícones ficam em `assets/buffs`, em SVG, e são gerados por `tools/art/generate_buff_icons.py` (só Python 3). Os dois continuam até o tempo acabar, mesmo trocando de mapa, viajando pelo waypoint ou indo para a cidade; só a morte encerra antes. O tempo corre também na cidade |
| 3 | Mini-chefe | Mapa 2 do ato 4 | O monstro mais forte do mapa, como elite, com 6 vezes a vida e 1,5 vez o dano. A cada 4 segundos acordado, marca no chão um círculo em volta de si e bate 1,2 segundo depois. Derrotado, solta 3 itens de qualidade de chefe, ouro, essências e talvez uma gema, além do drop normal de elite |
| 4 | Monstro do tesouro | Mapa 2 do ato 1, a partir do Pesadelo | O monstro mais rápido do mapa, com 4 vezes a vida, que não ataca e foge do jogador. Ao acordar, tem 20 segundos: o tempo aparece embaixo dele. Derrotado a tempo, solta 3 itens de qualidade de elite, muito ouro, essências e talvez uma gema. Se o tempo acabar, ele some |

O Strongbox nasce com uma raridade, sorteada pelo `weight` de cada uma, e cada raridade é melhor que a anterior em monstros e tesouro:

| Raridade | Chance | Ondas | Monstros (total) | Elites | Tesouro |
|---|---|---|---|---|---|
| Comum (branco) | 60% | 3 | 6, 8 e 10 (24) | 20% | 4 itens de elite, ouro ×25, 2 sorteios de essência |
| Mágico (azul) | 28% | 3 | 8, 10 e 12 (30) | 25% | 5 itens de elite, ouro ×35, 3 sorteios de essência |
| Raro (amarelo) | 10% | 4 | 8, 11, 14 e 17 (50) | 35% | 5 itens de chefe, ouro ×50, 4 sorteios de essência |
| Profano (vermelho) | 2% | 5 | 10, 13, 16, 19 e 22 (80) | 50% | 7 itens de chefe, ouro ×80, 6 sorteios de essência |

O nome fica sempre visível sobre ele, na cor da raridade (por exemplo "Strongbox Raro"), e a fechadura do meio e o brilho no chão usam a mesma cor. A arte é própria do projeto, inspirada nos baús de ferro com grade de outros jogos: armário alto de ferro escuro, porta dupla com grade em losango e três barras com travas. Ao vencer a última onda, ele explode (`StrongboxBurst`): estilhaços de ferro e madeira sobem, caem em volta e somem em pouco mais de um segundo, com uma nuvem de poeira no chão e faíscas na cor da raridade. Não há clarão; com **Sem clarões nem efeitos de área** ligado, saem menos estilhaços e sem faíscas. Depois ele fica quebrado (`strongbox_broken.png`, em `guardedChest.brokenTexturePath`), com as paredes rasgadas para fora e a fechadura pendurada. Os arquivos ficam em `assets/mechanics/strongbox_*.png` e são gerados por `tools/art/generate_strongbox.py` (Python 3 com Pillow): `python tools/art/generate_strongbox.py`. As raridades, as chances, as ondas e o tesouro ficam em `guardedChest.tiers` de `data/map_mechanics.json`. O id da mecânica continua `guarded_chest`, então os saves não mudam.

A liberação é por personagem e fica em `UnlockedMapMechanicIds` no save. Ao abrir um save antigo, os atos já terminados liberam as suas mecânicas. Mecânica, ato, mapa, dificuldade mínima, cor, ondas e recompensa ficam em `data/map_mechanics.json`. `MapMechanicDirector.Place` coloca qualquer mecânica em qualquer mapa de caça. O altar e os anéis do mini-chefe e do monstro do tesouro são desenhados por código e são provisórios.

No co-op, só quem abriu a sala gera a mecânica, com a liberação dele. Os monstros das ondas aparecem para todos e cada um rola os próprios drops, e o Strongbox também: todos o veem no mapa e no minimapa, com a mesma raridade e a mesma onda, e qualquer um pode abri-lo. O tesouro final do Strongbox, do Mini-chefe e do Monstro do tesouro cai para todos que estiverem no mapa, e cada um rola o próprio, com os bônus de Paragon de quem abriu a sala. Se quem abriu a sala for para a cidade pelo portal, as ondas esperam ele voltar, e um Strongbox fechado só abre com ele no mapa. O Altar e os losangos do Mini-chefe e do Monstro do tesouro ainda aparecem só para quem abriu a sala. O código fica em `MapMechanicChannel`, e `ProtocolVersion` subiu para 19.

### Bestiário

A tecla **B** abre o Bestiário, com uma página por ato e uma das Fendas: 32 monstros e chefes, cada um com retrato, um trecho de história e a contagem de abates do personagem. Um monstro nunca derrotado aparece como silhueta e "???". Com 25 abates (3 nos chefes) aparecem as resistências e fraquezas, e com 100 (10 nos chefes) ele fica **Dominado**, com o nome dourado. Não dá nenhum bônus de força. Abates no Campo de Testes não contam, e os do Tormento e das Fendas contam. Saves antigos começam com tudo zerado (`EnemyKills`). Textos e metas ficam em `data/bestiary.json`.

### Campo de Testes

Para testar as mecânicas, aperte **F9** com o jogo rodando pelo editor ou por `dotnet build` (build de debug). O herói vai para o **Campo de Testes**, um mapa de caça menor (72 × 52 blocos), gerado na hora com três de cada mecânica (Strongbox, Altar, Mini-chefe e Monstro do tesouro, `TestGrounds.CopiesPerMechanic`), mesmo que ainda não tenham sido liberadas. O aviso de entrada diz quantas foram colocadas, e o Tab mostra onde estão. Os bônus de Paragon valem nelas. O mapa usa o cenário do primeiro mapa de caça, no nível do personagem (ou no do mapa, se for maior), na dificuldade atual, com 18 grupos pequenos de 2 a 4 monstros, porque cada mecânica fica no lugar de um grupo. Não tem waypoint, então nada é salvo como liberado; a saída e o portal levam para a cidade do ato 1. Cada F9 gera um mapa novo. Não funciona com a sala (P) aberta, e no executável exportado o F9 não faz nada. O código fica em `TestGrounds`.

### Resistências e elites

Cada monstro e chefe pode resistir ou ser fraco a elementos, inclusive Físico (`resistances` em `data/enemies.json`, de -25% a 35%, nunca imune). O tema do mapa orienta: monstros de gelo resistem a gelo e são fracos a fogo, os de fogo do ato 4 o contrário, e assim por diante. Pesadelo soma 5% e Inferno 10% às resistências (`resistanceBonus` em `data/difficulties.json`), sem passar de 75%. O número de dano mostra "resistiu" em cinza ou "fraco!" em laranja, e a barra do chefe lista as resistências e fraquezas dele. O bônus raro **Ignora resistência** (5% a 12%, em arma e amuleto, a partir de Raro) desconta da resistência. A conta fica em `DamageFormula.ApplyResistance` e vale também para queimadura, sangramento e veneno. O DPS mostrado não considera alvo, então não muda. O boneco de treino não tem resistência. Os valores foram escolhidos para que, no Normal, uma build de um elemento só cause pelo menos 75% do dano em qualquer mapa e chefe (70% no Pesadelo e 65% no Inferno), e a vida dos monstros e chefes em `difficulties.json` caiu de 2% a 4% para compensar a perda média de dano.

**Resistências do herói.** Cada monstro e chefe bate com um elemento (`attackElement` em `data/enemies.json`; sem ele, Físico), e tudo que vem dele, como tiros, explosões e golpes no chão, usa o mesmo. O herói tem cinco resistências: Fogo, Gelo, Raio, Morte e Veneno, cada uma com teto de 75% (`DamageFormula.MaximumResistance`). O dano recebido passa primeiro pela armadura, que vale para todos os tipos, e depois pela resistência do elemento; contra dano Físico só a armadura vale (`CharacterStats.CalculateDamageTaken`). As invocações do herói usam as mesmas resistências. Elas vêm de:

- **Bônus de itens:** 4% a 10% de um elemento em escudo, elmo, peito, calça, botas e cinto; 2% a 4% de todas em escudo, peito, amuleto e anel, a partir de Raro e nível 20. Valem os tiers e a força pelo nível do item.
- **Gemas defensivas** (veja Gemas).

A ficha mostra as cinco na aba Defensivo; o Bestiário e a barra do chefe dizem com o que cada um ataca. Sem procurar, um herói fica entre 2% e 15%. Focando em um elemento, com bônus e gemas Perfeitas, chega a cerca de 57% no nível 10 e ao teto a partir do nível 60.

Elites (os monstros maiores, com o anel dourado) andam 25% mais rápido que o monstro comum, para correrem atrás do herói, mas nunca passam de 235 de velocidade antes da dificuldade e das regras da Fenda, abaixo dos 250 do herói mais lento. Monstros parados continuam parados. Elites também ganham uma habilidade, escrita acima deles antes de atacarem: **Veloz** (mais 35% de velocidade, somado ao bônus de elite e com o mesmo limite), **Blindado** (+15% de resistência a tudo) ou **Explosivo** (explode ao morrer, com o aviso no chão). A habilidade sai da posição em que o elite nasceu, então é a mesma para todos no co-op.

**XP e nível do mapa.** Um herói até 3 níveis acima do mapa recebe todo o XP dos monstros. Daí em diante perde 6% por nível, até o mínimo de 30%. Os números ficam em `data/experience_gap.json`, e o mapa do mundo mostra a porcentagem quando ela cai. Missões não têm corte.

## Paragon

O nível 100 continua sendo o máximo para atributos e pontos de magia. As janelas mostram os pontos livres e o total ganho (no máximo 100 de magia, 100 de aprimoramento e 400 de atributo). Um save acima do nível 100 abre no 100; se um personagem de qualquer nível tinha gasto mais pontos do que o nível permite, os pontos voltam para distribuir. Depois dele, toda a experiência vai para o **Paragon**, com níveis próprios: cada nível de Paragon dá 1 ponto (até o Paragon 100). A experiência do primeiro nível é parecida com a do nível 99 para o 100 e cresce 5% a cada nível. A subida de Paragon toca o som e enche vida e mana, como um nível normal. A experiência que sobra ao chegar no 100 já entra no Paragon.

Os pontos vão na segunda aba da janela do personagem (C ou K), **Paragon**, numa árvore chamada **Constelação**, inspirada no Atlas do Path of Exile 1. Ela fortalece as mecânicas de mapa: o centro, **Despertar**, dá 2% de chance de cada mecânica liberada aparecer a mais, e dele saem quatro ramos, um por mecânica, cada um com 5 nós:

| Nó | Strongbox | Altar | Mini-chefe | Monstro do tesouro |
|---|---|---|---|---|
| Presença (5 pontos) | +3% por ponto de chance de aparecer a mais | igual | igual | igual |
| Raridade (8) | +10% de peso para nascer azul, amarelo ou vermelho | +5% na força do bônus | +5% de raridade dos itens do tesouro | +5% de raridade dos itens |
| Intensidade (8) | +5% de monstros por onda | +10% de duração | +5% de vida e dano, e o tesouro cresce junto | +10% de tempo antes de fugir |
| Tesouro (8) | +5% de itens, ouro e essências | -5% na força do risco | +5% de itens, ouro e essências | +5% de itens, ouro e essências |
| Ponta (1) | Cofre Amaldiçoado: +60% de peso de raridade | Devoção Eterna: +50% de duração | Caçada Real: +50% no tesouro | Ganância: +10% de chance de aparecer |

Um nó só recebe ponto se um dos nós ligados antes dele já tiver ponto, a partir do Despertar. A árvore tem 121 pontos e o Paragon dá 100, então é preciso escolher. **Redistribuir paragon** devolve todos os pontos, sem custo. Os pontos valem para o personagem todo, não para cada build.

A chance de aparecer a mais vale em qualquer mapa de caça e nas Fendas, para cada mecânica liberada que ainda não esteja no mapa, sorteada a cada visita. Quantidades que não dão número inteiro (por exemplo, 4 itens com +10%) sorteiam a sobra: 4,4 itens dão 5 em 40% das vezes. A tela da Constelação mostra os bônus ativos de cada mecânica, e cada nó explica o efeito ao passar o mouse.

Tudo fica em `data/paragon.json`: nível máximo, pontos por nível, experiência, e cada nó com mecânica (`mechanicId`, vazio vale para todas), efeito (`SpawnChance`, `Rarity`, `Intensity` ou `Reward`), valor por ponto, máximo, posição, nós exigidos, texto e ícone. Os ícones ficam em `assets/paragon`, em SVG, e são gerados por `tools/art/generate_paragon_icons.py` (só Python 3). O código fica em `scripts/Paragon`: `ParagonProgress` guarda nível, experiência e pontos, e `MechanicBoostRules` aplica os bônus às regras de cada mecânica em `MapMechanicDirector`. A tela fica em `ParagonPage` e `ParagonTreeView`.

O save ganhou `ParagonLevel`, `ParagonExperience` e `ParagonRanks`; saves antigos abrem com Paragon 0. Se uma tabela mudar e os pontos salvos não forem mais válidos, eles voltam todos para o personagem. No co-op, as mecânicas são geradas por quem abriu a sala, então valem os bônus de Paragon dele, e o Paragon ainda não aparece para os amigos.

## Dificuldades

`data/difficulties.json` define Normal, Pesadelo e Inferno: nível somado aos inimigos, vida, dano, experiência e chance de itens raros. Derrotar o último chefe (Umbrael, no fim do ato 5) libera a seguinte; quem já tinha liberado pelo chefe do ato 3 ou do ato 4 continua com a dificuldade liberada, escolhida no mapa do mundo perto de um waypoint. O progresso dos mapas é separado por dificuldade.

Cada dificuldade tem degraus de vida e dano por nível em `progressionSteps`, que valem para os monstros comuns. No Normal eles sobem de ato em ato. No Pesadelo e no Inferno, os primeiros atos são reforçados, porque o herói chega do ato 5 com nível e itens acima deles, e o reforço diminui conforme o nível alcança o do herói. O nível dos monstros nunca passa de 100, então no Inferno o ato 5 inteiro é nível 100.

## Fendas

Depois de vencer Umbrael no Inferno, cada cidade ganha um portal vermelho na praça, acima da Bancada de Forja: as **Fendas**. Saves antigos que já venceram o Inferno abrem com o portal liberado. O portal abre a janela **Fendas**, onde o jogador escolhe o nível, do 1 até um acima do maior que já venceu, e vê como ele fica: nível dos monstros, vida e dano a mais sobre o Inferno, raridade dos itens, tempo e quantas mecânicas e regras ele terá. Não há nível máximo.

Cada Fenda sorteia um mapa de caça que já existe, com 5 tipos de monstro tirados de todos os atos e misturados, e um covil de chefe que já existe para o guardião. Não precisa de arte nova. O mapa não tem waypoint nem saída. As mecânicas liberadas na campanha (#39) aparecem sorteadas: 1 até o nível 4, 2 do 5 ao 9 e 3 a partir do 10.

- **Barra:** abates enchem a barra, mostrada no canto direito embaixo do nome do mapa, com o tempo e as regras. Monstro comum vale 1 e elite vale 4. A barra pede 65% dos pontos dos monstros que nascem no mapa, e o mapa tem 30% mais grupos que o mapa de caça de origem, então é preciso limpar boa parte dele antes do guardião. Embaixo da barra aparece quantos monstros comuns ainda faltam ("Faltam 400 monstros • elite vale 4"); cada elite conta como 4. No co-op, essa linha aparece só para quem abriu a sala, porque é quem conta os abates.
- **Guardião:** com a barra cheia, abre um portal vermelho ao lado do herói que leva ao guardião, num covil de chefe com o chefe do covil sorteado. Vencer o guardião solta o drop normal de chefe e mais 2 itens de qualidade de chefe, ouro e essências, com 2 itens a mais se foi dentro do tempo. A chance de o guardião soltar o único dele sobe de 22% para 32%, e ele dá os fragmentos do Inferno.
- **Tempo:** cada Fenda tem 6 minutos, contados desde a entrada. Vencer o guardião dentro do tempo libera o próximo nível e salva o recorde. Passar do tempo ainda dá a recompensa, mas não libera.
- **Morte:** morrer não encerra a Fenda. O herói volta na entrada do mapa ou do covil depois de 1,6 s, e o tempo ganha 15 s.
- **Voltar para a cidade:** apertar T na Fenda mostra um aviso antes, porque voltar encerra a Fenda. Depois de vencido o guardião, T volta direto. A saída do covil também leva para a cidade.
- **Regras sorteadas:** a partir do nível 5 a Fenda sorteia 1 regra, e a partir do 15 sorteia 2. As regras são: monstros velozes, robustos, ferozes ou resistentes, elites em bando e menos cura (toda cura do herói fica 40% menor: poções, regeneração, vida por acerto e por abate). Monstros velozes não aceleram o guardião.

Cada nível multiplica a vida dos monstros e do guardião por 1,17 e o dano por 1,09, a partir dos valores do Inferno: no nível 10 são 4,1 vezes a vida e 2,2 vezes o dano, no 20 são 19,7 e 5,1 vezes, e no 30, 95 e 12 vezes. Os monstros começam no nível 95 e sobem 1 por nível até 100. A raridade dos itens sobe 0,06 por nível até o teto de 2,0, alcançado no nível 20. No teto, a chance de um item sair Lendário vai de 5,5% (Inferno) para 7,9%, e a de Profano de 0,4% para 0,6%. Fica mais comum sem virar rotina. A experiência sobe 3% por nível.

O maior nível vencido fica salvo no personagem (`HighestRiftLevel`) e aparece na janela do personagem (C) e na tela de personagens. Todos os números ficam em `data/rifts.json`: crescimento por nível, tempo, penalidade, barra, pontos por monstro, mecânicas, regras e recompensa. O código fica em `scripts/Rifts` (`RiftPlanner` monta a Fenda a partir do nível e da semente, e `RiftRun` guarda barra, tempo e fase) e em `RiftDirector`, que liga tudo ao jogo.

No co-op, quem abriu a sala abre a Fenda, e os amigos entram com Ir até o grupo (P) e montam a mesma Fenda pela semente. Quem abriu a sala conta os abates e o tempo e manda a barra e o relógio para os outros duas vezes por segundo. A morte de um amigo custa os mesmos 15 s para todos, e o amigo volta na entrada sem sair da Fenda. Quando o guardião desperta, o portal aparece para todos, mas só quem abriu a sala entra, e quem estiver na Fenda segue junto para o covil. Cada jogador rola os próprios drops do guardião, e o recorde conta para cada um, desde que o nível seja no máximo um acima do recorde dele. Um amigo que volta para a cidade sai da Fenda, e se quem abriu a sala voltar, todos voltam.

### Chefes da Fenda

A janela das Fendas tem duas abas: **Níveis** e **Chefes**. A aba Chefes mostra um caminho com os chefes da Fenda, como o mapa dos atos: bloqueado (silhueta escura), liberado (com a cor do chefe) e derrotado (dourado, com ✔), seguido de um marco "Em breve" para o próximo degrau. Clicar num chefe mostra as mecânicas dele, numa área com rolagem de altura fixa para o botão de enfrentar ficar sempre visível, e o botão para enfrentá-lo.

- **Liberação:** vencer a Fenda do nível do chefe libera o chefe. São quatro: Gorrak (Fenda 5), Vexara (10), Morvhal (15) e Kael'thar (20). Acima da Fenda 20 não há mais trava.
- **Trava:** sem derrotar o chefe do nível 5, a Fenda 6 não abre. O mesmo vale para os próximos chefes. A aba Níveis avisa qual chefe falta.
- **Saves antigos:** a trava só vale daqui para a frente. Quem já tinha vencido uma Fenda acima do degrau continua abrindo o nível seguinte, e os chefes dos degraus já passados ficam disponíveis para enfrentar. Os chefes derrotados ficam salvos em `DefeatedRiftBossIds`; saves antigos abrem com a lista vazia.
- **A luta:** a arena é um covil que já existe, com o piso e o cenário de cada chefe (os pisos `void_sanctum` e `clockwork_hall` são novos). O chefe tem a força da Fenda do nível dele, sem regras sorteadas e sem tempo limite. Morrer leva para a cidade, e dá para tentar de novo quando quiser. A vitória solta o drop normal de chefe e um baú com 5 itens de qualidade de chefe, ouro e essências. Os drops exclusivos ficam para depois (#185).
- **Co-op:** quem abriu a sala abre a luta, e os amigos entram com Ir até o grupo (P). A luta é montada pelo nível e pela semente, como na Fenda. A vitória conta para quem já liberou aquele chefe.

Os chefes ficam em `data/rift_bosses.json` (nível, arena, piso, cenário, cores, mecânicas mostradas na aba e recompensa). O monstro fica em `data/enemies.json` e os números das mecânicas em `data/bosses.json`.

**Gorrak, o Abalo da Terra** (Fenda 5) é um colosso de pedra, com 2,5 vezes a vida base de Vulkhar:

- **Salto Sísmico:** marca o lugar onde vai cair (círculo vermelho no centro e anel tracejado de tremor em volta) e cai 1,25 s depois. O centro causa dano alto e **paralisa** por 1,6 s. O anel causa 30% do dano e paralisa por 1 s. O dash desvia. Ao cair, o chão racha e sobe poeira; a câmera não treme.
- **Chuva de Estalactites:** marca de 4 a 6 pontos, sendo até 2 perto do herói. As pedras caem depois de 1,6 s, causam dano e ficam no chão como rochas (no máximo 8; a mais antiga se desfaz).
- **Onda de Choque** (fases 2 e 3): se houver menos de 3 rochas, ele derruba estalactites antes. Depois de 2,4 s de aviso, uma onda sai dele e atravessa a arena. As faixas azuis atrás de cada rocha mostram onde ficar protegido. A onda quebra as rochas, e Gorrak fica exposto por 3,5 s, tomando 50% a mais de dano.
- **Fúria** (fase 3): três saltos seguidos.

**Vexara, a Tecelã do Vazio** (Fenda 10), no Santuário do Vazio:

- **Poças do Vazio:** marca o chão embaixo do herói de 4 a 6 vezes seguidas, a cada 0,55 s. Cada marca vira, depois de 0,9 s, uma poça que causa dano e deixa lento por 22 s, então a arena vai encolhendo.
- **Cópias do Vazio:** ela some e reaparece num dos quatro cantos da arena, com três cópias nos outros. Só a verdadeira faz sombra no chão. As cópias explodem depois de 6 s (5 s na última fase), com dano alto em volta.
- **Colapso** (fases 2 e 3): a arena escurece e só um círculo azul fica seguro. A cada 2 s (1,7 s na última fase) ele muda de lugar, e o próximo aparece tracejado. São 3 passos, ou 4 na última fase.

**Morvhal, o Arauto da Peste** (Fenda 15), no Charco da Peste:

- **Nuvem da Peste:** uma nuvem venenosa sai dele e persegue o herói mais perto por 12 s, a 120 de velocidade (o herói anda mais rápido). No co-op, cada jogador vê a nuvem atrás de si.
- **Esporos:** brotam quatro esporos nos cantos (`plague_spore`). Os que não forem destruídos em 8 s (7 s na fase 2 e 6 s na 3) estouram, com dano alto num raio grande, e somem.
- **Contágio** (fases 2 e 3): por 5 s o herói deixa poças de veneno por onde passa. As poças duram 6 s e só machucam depois de um instante, então quem anda para a frente não se machuca.
- **Peste** (abertura da fase 3): duas nuvens e o Contágio ao mesmo tempo.

**Kael'thar, o Relojoeiro Partido** (Fenda 20), no Salão das Engrenagens:

- **Rebobinar:** um relógio marca onde o herói está. 4 s depois ele volta para lá (`Player.ReturnTo`), e o relógio explode 0,9 s depois, com dano alto: é preciso sair correndo ou usar o dash.
- **Ponteiros:** dois ponteiros saem dele, um curto e lento e outro longo e rápido, girando por 6 a 7 s depois de 1,3 s de aviso.
- **Ampulheta** (fases 2 e 3): a arena se divide em quatro. A areia cai em dois cantos opostos, causa dano e deixa lento, e depois troca para os outros dois, 4 vezes (6 na última fase, mais rápido).
- **Hora Final** (abertura da fase 3): Ponteiros e Rebobinar ao mesmo tempo.

O status **Paralisado** é novo no herói (`Player.StrikeAndParalyze`): ele não anda, não ataca e não usa magias, mas pode tomar poção, e um anel amarelo mostra o tempo que falta. Depois de uma paralisia, ele fica 3 s sem poder ser paralisado de novo. As mecânicas novas são perigos novos (em `scripts/Combat/Hazards`: `SeismicLeap`, `Stalactite`, `Shockwave`, `VoidPool`, `VoidClone`, `Collapse`, `PlagueCloud`, `SporeBurst`, `Contagion`, `Rewind`, `ClockHands` e `Hourglass`) que vão pela rede como os outros, então `ProtocolVersion` subiu para 15. A Nuvem, o Contágio e o Rebobinar acompanham os heróis de cada jogo, então no co-op cada um lida com os seus.

### Tormento e chefe final

O topo do endgame. Regras em `data/torment.json`:

- **Chaves:** vencer uma Fenda de nível 25 ou mais tem 25% de chance de dar uma **Chave do Tormento** de um dos quatro chefes, sorteado. A chave vai direto para o personagem, como os fragmentos de chefe (`TormentKeys` no save), e aparece na aba Chefes. Cada jogador sorteia a própria chave no co-op.
- **Enfrentar no Tormento:** a partir da Fenda 25, a aba Chefes mostra o botão **Tormento**, ao lado de **Enfrentar**, com o número de chaves daquele chefe. É preciso ter derrotado o chefe normal. Entrar gasta 1 chave. A luta tem a força de uma Fenda 28 (`fightRiftLevel`) e cada chefe ganha uma mecânica a mais, que a aba mostra quando o herói chega à Fenda 25:
  - **Gorrak, Desabamento:** o chão desaba em faixas que atravessam a arena, uma depois da outra. Uma faixa vizinha à do herói fica de fora.
  - **Vexara, Cópias que Atacam:** três ecos cercam o herói e disparam raios que se cruzam nele, duas vezes.
  - **Morvhal, Florada:** quatro anéis de esporos estouram em volta dele, do mais perto ao mais longe.
  - **Kael'thar, Badaladas:** as doze horas de um relógio em volta do centro da arena explodem uma a uma, e o centro bate no fim.
  As quatro usam explosões, raios e esporos que já existiam (`HazardSequenceAction`), então o co-op já mostra tudo igual para todos. O dano e o raio de cada uma ficam em `tormentDamage` e `tormentRadius`, em `data/bosses.json`.
- **Drops do Tormento:** o baú do Tormento (`reward`), chance de item Profano (35%), +30% de chance do único do chefe e 1 Essência da Ascensão.
- **Selos:** a primeira vitória no Tormento de cada chefe dá um Selo (`TormentVictoryIds` no save, marcado com um ponto rosa no caminho). Saves antigos abrem sem Selos e sem chaves.
- **Chefe final:** com os quatro Selos, abre-se **Nyxhar, o Coração da Fenda**, o quinto ponto do caminho. Não gasta chave e tem a força de uma Fenda 30 (`finalFightRiftLevel`). Mistura as mecânicas dos quatro (`ConvergencePattern`): na fase 1, Salto Sísmico, Poças do Vazio e Estalactites; na fase 2, Nuvem da Peste, Ponteiros, Esporos e Cópias do Vazio; na fase 3, as quatro mecânicas do Tormento, dois Saltos e o Colapso. Sempre solta um item Profano e 1 Essência da Ascensão, além dos três únicos exclusivos dele (Coração Partido das Fendas, Elmo dos Quatro Selos e Arco da Convergência), que também saem pelos fragmentos na mercadora.
- **Co-op:** quem abre a sala usa a chave, e os amigos entram com Ir até o grupo, que mostra "chefe da Fenda nível 5 no Tormento" ou "chefe final das Fendas". O modo da luta vai junto com a expedição, então `ProtocolVersion` subiu para 17. Cada jogador ganha o próprio Selo.

### Contratos da semana e Caçadora

Toda semana (de segunda a domingo, pelo calendário ISO, no horário UTC) aparecem **3 contratos**, sorteados pelo número da semana. Por isso são os mesmos para todos os jogadores (`ContractBoard`). Tipos (`data/contracts.json`):

| Contrato | Conta quando |
|---|---|
| Vencer uma Fenda nível X ou mais sem ninguém morrer | a Fenda termina sem nenhuma morte no grupo (`RiftRun.DeathCount`) |
| Abrir N Strongbox do tipo Raro ou melhor | uma Strongbox de raridade Rara, Lendária ou Profana é aberta |
| Derrotar um chefe da Fenda em menos de 2:30 | o tempo conta da chegada na arena até a vitória |
| Derrotar o chefe de um ato numa dificuldade | o chefe do covil daquele ato cai naquela dificuldade |
| Derrotar N monstros elite | cada elite morto |
| Completar N mecânicas de mapa | Strongbox, Altar, Covil do Campeão ou Tesouro (`MapMechanicSite.Completed`) |

Cada contrato cumprido paga na hora as **Marcas do Caçador** dele, com um aviso na tela. As Marcas ficam na carteira da conta, junto com o ouro (`wallet.json`), e valem para todos os personagens. O progresso fica salvo no personagem (`Contracts` no save) e zera na virada da semana. Saves antigos começam sem progresso. No co-op, cada jogador conta o próprio progresso com o que acontece na tela dele. O Strongbox do grupo conta para todos que estiverem no mapa quando ele é vencido.

O quadro **Contratos da semana** fica embaixo do minimapa, com o progresso de cada um (fica escondido durante a Fenda, quando o painel da Fenda ocupa o lugar).

A **Caçadora** fica em todas as cidades, ao lado da praça (`HunterCell` em `TownLayoutGenerator`, cena `scenes/Hunter.tscn`). A janela dela mostra as Marcas, os contratos, o tempo até a próxima semana e a troca: pacotes de essências (Caos, Perfeição, Âncora, Mutação e Ascensão) e o **Baú do Caçador**, que entrega um item de chefe do tipo escolhido (arma, elmo, anel...), de uma classe que o personagem pode usar, e a **Chave do Tormento** do chefe escolhido (só a partir da Fenda 25). Preços e quantidades ficam em `offers`, em `data/contracts.json`. A arte é própria do projeto, desenhada por `tools/art/illustrated/generate_town.py`. Ela é gerada por `tools/art/generate_hunter.py`: `python tools/art/generate_hunter.py`.

## Bancada de Forja

Na cidade, 3 itens do mesmo tipo e da mesma raridade viram 1 item da raridade seguinte. O nível é a média dos três.

A bancada é uma janela só, com quatro seções na lateral (`scripts/Interface/Workbench`):

| Seção | O que faz |
|---|---|
| **Forjar** | Junta 3 itens em 1. Lista as combinações prontas na mochila; clicar em uma já coloca os 3 itens. Itens com cadeado não entram |
| **Aprimorar** | Caos, Perfeição, Âncora, Mutação, Ascensão e Vínculo |
| **Encaixes** | Abertura, Selo e engaste de gemas |
| **Gemas** | Tabela com todas as gemas por tipo e qualidade, para juntar 3 em 1 |

O item escolhido continua na bancada ao trocar entre Aprimorar e Encaixes. Cada bônus aparece com a faixa, uma barra de qualidade e o que vai acontecer com ele (sai, fica, novo valor); depois de usar, mostra o que é novo e o valor de antes. Clicar numa essência ou gema da aba Cristais do inventário abre a seção dela. Itens equipados precisam ser tirados antes.

| Essência | O que faz |
|---|---|
| do Caos | Sorteia de novo todos os bônus do item, inclusive quais são |
| da Perfeição | Mantém os bônus e sorteia de novo os valores, dentro da faixa de cada um |
| da Abertura | Abre um encaixe, até o máximo da raridade |
| do Selo | Fecha um encaixe vazio e troca por um bônus extra, uma vez por item |
| da Âncora | Trava um bônus escolhido. O próximo Caos sorteia os outros e mantém esse, com o mesmo valor |
| da Mutação | Troca um bônus escolhido por outro sorteado. Os demais não mudam |
| da Ascensão | Sobe a raridade em um degrau (Mágico → Raro → Lendário), mantém os bônus e sorteia os que faltam |
| do Vínculo | Transforma um item Raro ou melhor em peça de um conjunto da classe do personagem, sorteado entre os que usam aquela peça. Os bônus não mudam. Em uma peça de conjunto, troca o conjunto |

O atributo base e o nível nunca mudam, e a raridade só muda com a Ascensão. Antes de confirmar, a janela mostra o que pode mudar e as faixas; depois, compara o antes e o depois. O resultado não pode ser desfeito. Itens comuns não aceitam Caos nem Perfeição. O Selo nunca fecha encaixe com gema, e o Caos sorteia um bônus a mais em item selado. Na Âncora e na Mutação, clique no bônus do item em que quer usar.

- **Âncora:** só um bônus fica travado por vez. A trava aparece na descrição do item ("Âncora: ... fica no próximo Caos") e some no Caos seguinte, que guarda o bônus travado e sorteia o resto. Perfeição, Selo, Abertura, gemas e Ascensão mantêm a trava. A trava fica salva no próprio item (`AnchoredStat`), e itens de saves antigos abrem sem trava. Ela vai junto com o item no chão e nas trocas, então `ProtocolVersion` subiu para 16.
- **Mutação:** não troca o bônus travado, e o bônus novo nunca repete um que o item já tem.
- **Ascensão:** não funciona em Comum, Lendário, Profano, Único nem Heroico. Os bônus atuais e os valores deles ficam iguais; os que faltam saem na faixa da raridade nova, e a Perfeição depois sorteia todos de novo nessa faixa. Item selado continua com o bônus extra. O degrau seguinte de cada raridade fica em `ascendsToId`, em `data/rarities.json`.

**Usar direto do inventário:** fora da bancada, botão direito numa essência ou gema da aba Cristais "pega" ela. O cursor vira o ícone, o inventário volta sozinho para a aba Mochila e a mochila destaca os itens em que ela serve e escurece os outros. Passar o mouse num item mostra o motivo quando não serve (o mesmo texto da bancada, ou "Item travado"). Clicar num item que serve aplica o efeito na hora, em qualquer lugar do mundo, sem abrir a bancada: o item brilha, e a descrição ao lado já mostra os atributos novos. O custo em ouro é o mesmo da bancada e aparece ao passar o mouse no item, antes do clique. Âncora e Mutação abrem embaixo do item uma lista com os bônus do item, para escolher em qual agem. Shift + clique usa e mantém na mão, para usar várias vezes seguidas (vários Caos, por exemplo). Para ver a prévia, as faixas e o antes e depois, use a bancada na cidade. Botão direito, Esc ou um clique fora da interface soltam o que está na mão. Itens equipados não recebem, e o aviso pede para tirar o item. A mochila e a bancada usam a mesma regra, o mesmo custo e a mesma aplicação (`CurrencyApplier`, que usa `EssenceCrafter` e `GemSocketer`).

Uma essência que não serve para o item fica apagada, mas pode ser clicada: a barra de baixo mostra o motivo, ou o que ela faz e o custo quando serve. O texto curto do cartão fica em `summary`, em `data/essences.json`. Cada uso gasta 1 essência e ouro, que cresce com o nível do item.

### Gemas

Os itens nascem com 0 até o máximo de encaixes da raridade (`maximumSockets` em `data/rarities.json`: Comum 1, Mágico 1, Raro 2, Lendário 2, Profano 3, Único 2, Heroico 3). Os encaixes aparecem como bolinhas no canto do ícone (cheias com a cor da gema, vazias com contorno) e na descrição do item.

`data/gems.json` define 17 tipos: dez comuns (Rubi: vida, Safira: mana, Ônix: armadura, Diamante: crítico, Granada: dano físico, Cornalina: fogo, Água-marinha: gelo, Citrino: raio, Obsidiana: morte, Esmeralda: veneno), sete defensivos com corte em forma de escudo (Opala de Fogo, Pedra da Lua, Topázio, Ametista e Jade: 5% de resistência a Fogo, Gelo, Raio, Morte e Veneno; Pérola: 2% de todas; Hematita: 2% de bloqueio, nos valores da Perfeita) e quatro qualidades (Lascada 40%, Comum 60%, Polida 80% e Perfeita 100% do valor do tipo). O valor cresce com o nível do item, como os bônus normais (as de porcentagem começam em 40% e chegam ao valor cheio no nível 60), para a gema completar o item sem passar dos bônus dele. Gemas caem de qualquer monstro, com chance maior em elites e chefes; Perfeita não cai, só sai da melhoria.

As gemas ficam na aba **Cristais** do inventário, como as essências (veja abaixo). Na bancada, **Encaixes** mostra os encaixes do item escolhido, as gemas que você tem e o bônus exato antes de engastar; **Gemas** junta 3 iguais em 1 da qualidade seguinte, por ouro. A mercadora retira as gemas de um item por ouro (marque **Retirar gemas em vez de vender** e clique no item): a gema volta para a bolsa e o item fica inteiro. Forjar 3 itens devolve as gemas deles. Vender, guardar no baú e trocar com amigos levam as gemas junto com o item. O bônus entra nos status, no dano, no DPS e na comparação. No baú, a aba Moedas tem um grupo de gemas e outro de gemas defensivas. Ícones próprios em `assets/gems`, desenhados por código (os das defensivas, por `tools/art/generate_defensive_gems.py`).

As essências são raras: caem de elites, chefes e tesouros e são salvas no personagem. Em média, uma Fenda dá 1 Caos, e a Perfeição leva cerca de 20 Fendas. Uma Fenda tem perto de 70 elites, então a chance de elite pesa tanto quanto a do guardião. Tesouros (Strongbox, mini-chefe, monstro do tesouro) sempre sorteiam essência com a chance de chefe. O inventário tem duas abas: **Mochila**, com os itens, e **Cristais**, com as essências e as gemas. Cada tipo tem um lugar fixo na aba Cristais (`CurrencyBoard`, o mesmo quadro da aba Moedas do baú), com a quantidade no canto; o que o personagem não tem aparece apagado. Os cristais não ocupam os 64 espaços da mochila e são coletados mesmo com ela cheia, até o limite de 999 por tipo, quando aparece o aviso "Limite de... atingido". O save continua igual (`Essences` e `Gems`). Com o baú aberto, clique guarda 1 e Shift + clique guarda a pilha; com a bancada aberta, clique escolhe a essência ou a gema. O ouro fica ao lado do botão Organizar. `data/essences.json` define nome, efeito, ícone, custo em ouro, chance de drop de elite e de chefe, a chance extra no baú dos chefes da Fenda (`riftBossDropChance`) e o limite da pilha. Âncora e Mutação são incomuns; a Ascensão quase não cai de elites e chefes comuns e sai principalmente dos chefes da Fenda (10% por vitória, fora as rolagens normais de essência). Ícones próprios, em `assets/essences`; os da Âncora, da Mutação e da Ascensão são gerados por `tools/art/generate_essence_icons.py` (Python 3 com Pillow): `python tools/art/generate_essence_icons.py`.

## Itens, baú e troca

Qualquer personagem encontra itens de todas as classes, mas só equipa os da própria classe. Raridades: Comum, Mágico, Raro, Lendário e Profano, além de Único e Heroico, só dos chefes.

O personagem tem 9 espaços de equipamento: arma, escudo, capacete, armadura, cinto, calça, botas, anel e amuleto. O cinto serve para todas as classes e tem três modelos: Faixa de Tecido (mana), Cinto de Couro (vida) e Cinturão de Ferro (armadura). Além de vida, mana, armadura, regeneração, Vitalidade e Energia, ele é o único item que sorteia bônus de poção: mais cura das poções de vida, mais mana das poções de mana e +2 poções de vida ou de mana carregadas. O stat de cada poção fica em `restorationStat` e `capacityStat` de `data/potions.json`. Tirar ou trocar um cinto que aumenta o limite não apaga as poções que sobraram: só impede pegar ou comprar mais até ficar abaixo do novo limite. Saves antigos abrem com o espaço de cinto vazio.

Elmo, armadura, calça, botas e escudo têm três modelos, de pesos diferentes. Cada peso tem um foco no atributo base: o leve dá mana ou velocidade, o médio é o item de antes e o pesado dá vida ou armadura. Anel e amuleto também têm três modelos, cada um com um foco: Anel de Osso (crítico), Anel de Safira (mana), Anel de Rubi (vida), Amuleto Lunar (mana), Amuleto de Âmbar (dano crítico) e Amuleto do Lobo (regeneração de vida). O foco aparece embaixo da raridade na descrição e fica em `focus` de `data/items.json`. Os modelos novos caem, aparecem na mercadora e entram na forja como os outros do mesmo tipo. Os itens que já existiam continuam com o mesmo id e os mesmos valores, então os saves não mudam. Os ícones leve e pesado vêm do pacote da AssetSmithy, e as pedras dos anéis e amuletos novos foram recoloridas a partir dos nossos.

**Implícitos e bases de classe.** Todo item nasce com o implícito da base (`baseStat`), sempre o mesmo atributo, com valor entre um mínimo e um máximo. Os outros bônus são sorteados e seguem os tiers. Na descrição, uma linha separa os implícitos dos sorteados, e nenhuma essência muda um implícito. Além das bases comuns, cada classe tem um grupo de bases com **dois** implícitos (`secondBaseStat`) que ajudam qualquer build dela:

| Peça | Guerreiro | Mago | Arqueiro |
|---|---|---|---|
| Elmo | Elmo do Berserker: vida e força | Diadema Arcano: dano de habilidade e mana | Elmo do Caçador: destreza e chance crítica |
| Peito | Peitoral do Jarl: armadura e bloqueio | Manto Estelar: mana e dano de habilidade | Gibão do Patrulheiro: vida e velocidade de ataque |
| Calça | Grevas de Guerra: armadura e dano físico | Calça Ritual: inteligência e regeneração de mana | Calça do Batedor: destreza e dano crítico |
| Botas | Botas de Marcha: movimento e velocidade de ataque | Botas Etéreas: movimento e velocidade de conjuração | Botas Silenciosas: movimento e chance crítica |
| Cinto | Cinturão de Batalha: vida e vida por abate | Cinto de Runas: mana e recarga | Cinto da Aljava: destreza e velocidade de ataque |
| Amuleto | Dente de Urso: dano físico e força | Olho Arcano: dano de habilidade e inteligência | Olho de Falcão: dano crítico e destreza |
| Anel | Anel de Sangue: velocidade de ataque e vitalidade | Anel do Conjurador: velocidade de conjuração e dano de habilidade | Anel da Mira: chance crítica e velocidade de ataque |
| Escudo | Escudo do Juramento: bloqueio e vida por abate | Égide Arcana: mana e recarga | não usa |

Elas têm `familyId` em `data/items.json`. Só o implícito é focado: qualquer personagem pode vestir, os bônus sorteados podem ser de qualquer classe, como nas bases comuns, e a mercadora vende todas, para dar espaço a builds diferentes. As recompensas de missão e do Baú do Caçador, que são uma peça só, preferem as da classe do personagem. Armas, itens de build e Únicos continuam presos à classe deles. Caem com a mesma chance das bases comuns. Com itens Raros de nível 60, o conjunto completo dá de 4% a 12% a mais de dano que as bases comuns; Mago e Arqueiro perdem de 4% a 8% de vida. Os ícones são recolorações dos nossos, feitas por `tools/art/generate_class_items.py`.

O Profano é o item de maiores números: além de 6 bônus, cada valor sai entre 85% e 100% da faixa (`minimumRoll` em `data/rarities.json`), no drop, na mercadora, na forja e nas essências, porque todos passam por `LootGenerator.RollStat`. Com isso, os bônus dele saem sempre no tier mais alto do nível do item. O Lendário sorteia em toda a faixa. A diferença aparece embaixo da raridade, pelo `description` de cada raridade.

As poções de efeito dão um bônus por alguns segundos: Vento (+25% de velocidade de movimento), Fúria (+20% de velocidade de ataque), Foco (+20% de velocidade de conjuração) e Poder (+20% de dano). Elas não são compradas por unidade: cada uma guarda até 60 cargas e cada uso gasta 30. Cada abate dá 1 carga a todas as poções de efeito equipadas, elites dão 5, e cada 10% da vida de um chefe dá 5. Em grupo, os abates de qualquer jogador no mapa também contam, e a fonte da cidade enche tudo. Usar a mesma poção com o efeito ativo só renova o tempo; poções diferentes ficam ativas juntas. O efeito entra nos atributos e no DPS mostrado, e acaba ao morrer ou entrar na cidade, com um anel suave na cor da poção em volta do herói. Enquanto dura, o ícone da poção aparece embaixo da moldura do herói com o tempo que falta, na mesma barra dos efeitos do Altar (`ActiveEffectIconBar`). São 4 espaços de poção, em Q, E, R e G, mostrados no inventário (I) embaixo do boneco, com a tecla, o ícone e a quantidade (vida e mana) ou os usos (efeito). Clicar num espaço abre a lista para escolher o que vai nele: vida, mana, uma poção de efeito que ele tenha ou Vazio. A poção de efeito só faz efeito quando é usada pela tecla, não por estar no espaço; a dica mostra o efeito, as cargas e o tempo que falta quando ela está ativa. A barra fica em `PotionSlotBar`. Cada poção fica em um só espaço, e escolher uma que já está em outro troca as duas de lugar. Trocar de espaço não enche as cargas. As poções de efeito são compradas uma vez na mercadora, pelo `price` da tabela, e ficam do personagem para sempre. Todo personagem começa com vida em Q, mana em E, Poder em R e a poção de velocidade da classe em G (Fúria no Viking, Foco no Arcanista), e saves antigos abrem assim, sem cargas. Os valores ficam em `data/effect_potions.json`, e os ícones são recolorações da nossa poção de vida.

Um item novo nunca repete atributo: o sorteio dos afixos ignora o atributo base do item e, depois de cada afixo, os outros do mesmo atributo. Isso vale para o drop, a forja e a mercadora. Itens antigos com atributo repetido continuam como estão.

Na descrição do item, a bolinha depois do atributo base (nos bônus, o tier ocupa esse lugar) mostra a qualidade do valor que saiu: vermelha é fraca, verde é boa, azul é quase máxima e dourada é o máximo, com o atributo também em dourado. Segurar Alt mostra a faixa possível, como `+12 Dano (8–14)`. A faixa vem do tipo do item, da raridade e do nível, pela mesma conta do sorteio, em `StatScaling`. A qualidade do item, de 0% a 100%, é a média dos atributos. Atributos de valor fixo não entram na média. Se uma tabela mudar e um item antigo ficar fora da faixa nova, ele conta como mínimo ou máximo, sem mudar o valor.

O personagem tem dois conjuntos de arma e escudo. Os botões **1** e **2** em cima da arma e do escudo mostram o conjunto em uso, e clicar no outro (ou apertar X, com 0,5 s de recarga) troca na hora, inclusive em combate. Só o conjunto em uso conta nos status, no DPS e na aparência; o outro fica guardado fora da mochila, no save do personagem (`ReserveWeaponSet`), e não vai pela rede. Saves antigos abrem com o equipamento atual no conjunto 1 e o conjunto 2 vazio.

O inventário vai até perto do fim da tela, com a mochila ocupando o que sobrar da altura. Ele mostra os espaços de equipamento sobre uma parede de pedra, os 4 espaços de poção embaixo do boneco, o DPS do ataque básico no resumo, pela mesma conta das descrições de magia (`DamageEstimator`), e o ouro ao lado do botão Organizar. A contagem da mochila fica vermelha e avisa "quase cheia" a partir de 90%.

Ao equipar, trocar ou tirar um item, o ícone desliza entre a mochila e o equipamento, e o espaço que recebe o item brilha de leve na cor da raridade. Na troca, o item antigo volta para a mochila ao mesmo tempo, e uma arma de duas mãos leva junto o escudo. Os valores do painel que mudaram piscam em verde se subiram e em vermelho se caíram. Se o item não puder ser equipado ou tirado, o espaço dele balança junto com o aviso. A troca acontece na hora e o efeito é só visual, dura até 0,25 s e não segura os cliques.

O baú da cidade é compartilhado entre os personagens do mesmo computador. A arte é própria do projeto, desenhada por `tools/art/illustrated/generate_town.py`: baú de madeira com tampa abaulada, aro e duas cintas douradas com rebites, cadeado no meio e uma lateral para dar volume. A mesma cena (`scenes/Stash.tscn`) é usada em todas as cidades. A primeira aba é **Moedas**, fixa; depois vêm as abas de itens, cada uma com 96 espaços (12 × 8), nome e cor. O jogo começa com 4 abas, e o botão **+** compra mais uma com ouro da conta: 3.000 a primeira, dobrando a cada nova, até 20 abas (`data/stash.json`). Quando as abas não cabem, as setas rolam a barra, e o botão **≡** lista todas. Botão direito numa aba (ou **Editar aba**) abre o campo de nome e as cores. Cada item fica no espaço onde foi guardado: arrastar move para outro espaço (trocando de lugar com o que estiver lá) ou, soltando sobre uma aba, para o primeiro espaço livre dela. Clique tira o item para a mochila; clique num item da mochila guarda na aba aberta. **Organizar** arruma só a aba aberta. Botão direito numa aba também escolhe o que ela **recebe**: tipo de item, classe e raridade mínima (`Affinity` em cada aba). Ctrl + clique num item da mochila e o botão **Guardar tudo** mandam cada item para a primeira aba que recebe aquele item e tem espaço; se nenhuma recebe, vai para a aba aberta. Guardar tudo salva o baú uma vez só e avisa quantos itens não couberam. **Organizar por** arruma a aba aberta por raridade, tipo, nível ou classe. Shift + botão direito num item da mochila põe ou tira um cadeado: item travado não é vendido, não vai para a forja, não é jogado no chão e fica fora do Guardar tudo. O cadeado fica no save do personagem (`LockedItemIds`) e sai quando o item deixa o personagem. O campo **Buscar** do baú (Ctrl + F para focar, Esc para limpar) destaca com contorno dourado os itens da aba e da mochila que combinam e escurece os outros; as abas com algum resultado ganham um ponto no nome. A busca olha nome, tipo, raridade, classe e atributos do item, e ignora acento e maiúsculas, como o filtro de loot (`ItemSearch`). As abas ficam em `user://account/stash_tabs.json`. Na primeira abertura, os itens do baú antigo (`stash.json`, que não é apagado nem alterado) são copiados para as primeiras abas, na mesma ordem.

A aba **Moedas** mostra as moedas em grupos (Essências, Gemas, Fragmentos e outros), com um lugar fixo para cada uma e a quantidade no canto do ícone, sem ocupar os espaços dos itens. Moeda zerada aparece apagada, e um grupo só aparece quando tiver alguma moeda. Com o baú aberto, clique numa essência do inventário para guardar 1, ou Shift + clique para guardar todas. No baú, clique tira 1, Shift + clique tira tudo que couber no personagem e o botão direito abre um campo para escolher a quantidade. Os lugares vêm de `data/stash_currencies.json`, com grupo, linha e coluna, e os grupos de `data/stash_currency_groups.json`: moedas novas, como as gemas, entram como uma linha nova. As quantidades ficam em `user://account/stash_currencies.json`. Cada troca fica registrada no baú e no personagem até os dois arquivos serem salvos, e o jogo termina a troca pendente ao abrir, então fechar no meio não perde nem duplica. O conteúdo do baú nunca vai pela rede.

Na sala (P), um jogador hospeda e até 3 entram pelo endereço dele (porta UDP 24545). A troca só acontece quando os dois confirmam a mesma oferta. Quem está na sala e no mesmo lugar aparece para os outros com nome, level, classe, aparência e arma. Quem abriu a sala escolhe o mapa: ele, a dificuldade e a semente da geração vão para os outros, que montam o mesmo mapa. Quem estiver no mapa com ele segue junto pelas saídas e pelo waypoint, e quem estiver na cidade usa Ir até o grupo na sala (P) e chega ao lado dele. Convidados não abrem mapas sozinhos. Se quem abriu a sala sair do mapa, sem ser pelo portal da cidade, os outros voltam para a cidade. Waypoints e progresso de dificuldade só contam na dificuldade do próprio jogador. Nos mapas de caça, o grupo luta contra os mesmos monstros. Quem abriu a sala gera os monstros e, enquanto está no mapa, controla posição, vida, morte e efeitos de estado; os outros mostram cópias. Se ele voltar para a cidade pelo portal, o controle passa para um amigo que ficou no mapa, e os monstros continuam andando e atacando. Na volta, ele recebe o estado atual e retoma o controle. Quem controla os monstros recebe o dano dos outros: cada um calcula o dano dos próprios golpes e magias, inclusive os efeitos de estado, e quem controla aplica no monstro e avisa quando ele morre. Os monstros perseguem e atacam qualquer jogador do mapa. Na morte de um monstro, cada jogador no mapa ganha a experiência inteira, com a mesma penalidade por diferença de level de quem joga sozinho, e rola os próprios drops, sem disputa. A vida dos monstros sobe 60% para cada jogador a mais no mapa (`healthPerExtraPlayer` em `data/group.json`), e muda na hora quando alguém entra ou sai, mantendo a porcentagem de vida. Quem morre em grupo volta para a cidade como pelo portal: o mapa dos outros continua igual, e o portal da cidade leva de volta ao grupo. Sozinho, a morte continua levando para a cidade com um mapa novo depois. Ataques, magias, tiros dos monstros e explosões aparecem para todos, mas cada jogo só conta o dano no próprio herói. Para mostrar as magias dos amigos do jeito certo, cada jogo recebe o equipamento, as magias e os atributos dos outros; mochila e baú não passam pela rede. Na caverna do chefe, o grupo luta contra o mesmo chefe: quem controla os monstros roda os ataques, e as áreas de perigo, fases, escudo, avisos e lacaios aparecem para todos. Cada área de perigo atinge o herói de cada jogo, e a investida acerta qualquer jogador no caminho. O chefe persegue o jogador mais perto. Quem morre na caverna volta para a cidade e entra de novo pelo portal; a luta só reinicia quando o último jogador que restava morre. Derrotar o chefe conta para quem estava na caverna, na própria dificuldade. Todos precisam estar com a mesma versão do jogo.

## Ouro e mercadora

Equipamentos no chão só são coletados com clique no nome, e o herói anda até o item, ou com F perto dele, que pega o mais próximo. Andar, atacar, usar magia ou esquiva cancela a ida até o item. Com a mochila cheia, o item fica no chão e aparece o aviso "Mochila cheia". Ouro e poções continuam coletados ao passar perto, e o Bolsinho (veja abaixo) busca ouro, essências e gemas.

Na mochila, clique ou botão direito equipa o item. Com baú, mercadora, bancada ou troca abertos, o clique (ou Ctrl + clique) manda o item para a janela aberta, e o botão direito continua equipando. Ctrl + botão direito em um item da mochila (sem cadeado) o joga no chão, perto do herói, para ser pego de volta como qualquer drop. Itens equipados precisam ser tirados antes. O item jogado some depois de 10 minutos, ao sair do mapa ou ao fechar o jogo, porque itens no chão não entram no save; o primeiro uso mostra esse aviso. O personagem é salvo logo depois de jogar e de pegar um item. Na sala de amigos, na mesma cidade ou no mapa do grupo, todos veem o item jogado e qualquer um pode pegar. Quem abriu a sala decide quem pegou primeiro, então o item nunca duplica. O item só sai da mochila de quem jogou depois que a sala confirma: se a conexão cair antes, ele continua na mochila. Com a mochila cheia, o item continua no chão. Ele some depois de 10 minutos ou quando ninguém mais está naquele lugar.

O botão Filtro de loot do menu (Esc) esconde equipamentos no chão. O item aparece se a raridade estiver marcada **e**, quando houver atributos marcados, tiver pelo menos um deles com qualidade igual ou acima da mínima escolhida, a mesma qualidade de 0% a 100% da descrição do item. Sem atributo marcado, vale só a raridade; para ver qualquer raridade com Inteligência, marque todas as raridades e Inteligência. A busca de atributos ignora acento, maiúsculas e a terminação o/a, então "critico" acha Chance crítica e Dano crítico. O item escondido continua no chão, sem nome nem brilho e com o ícone apagado; não é pego com F nem com clique, e segurar Alt mostra todos de novo. Raridades com `isAlwaysShownOnGround` em `data/rarities.json` sempre aparecem; hoje só o Profano. O filtro vale na hora, inclusive para itens que já estão no chão, fica em `user://settings.json` para todos os personagens e começa mostrando tudo. Voltar ao padrão também mostra tudo. Em grupo, cada jogador usa o próprio filtro.

Monstros derrubam ouro, coletado ao passar perto. Elites e chefes sempre derrubam. O total é da conta, vale para todos os personagens do computador e fica em `user://account/wallet.json`.

A mercadora de cada cidade compra qualquer item da mochila e vende equipamentos da classe e do level do personagem, até Raro, além de poções acima das que a fonte repõe, até o limite que o personagem carrega; o botão mostra quantas ele tem e o limite. O estoque muda quando o personagem volta de um mapa. Um botão vende de uma vez os itens das raridades com `isSoldInBulk` em `data/rarities.json`, menos os comprados ou recuperados na mesma visita. Enquanto a janela está aberta, os últimos 64 itens vendidos podem ser recuperados pelo mesmo preço, e um item comprado pode ser devolvido pelo que custou.

`data/economy.json` controla ouro e preços, `saleValue` e `stockWeight` em `data/rarities.json` definem valor e chance no estoque, e `price` em `data/potions.json` define o preço das poções. Ouro ainda não entra na troca direta entre jogadores, só no mercado.

### Mercado dos jogadores

Só no online, e separado da Mercadora: vender para ela continua igual. A **banca do mercado**, de toldo azul e creme, fica em todas as cidades, à esquerda da praça (`MarketCell` em `TownLayoutGenerator`, cena `scenes/MarketStand.tscn`), e aparece em azul no minimapa. A janela tem duas partes:

- **Comprar:** ao digitar, aparece uma lista de itens e atributos (`MarketSuggestionField`). Cada escolha vira um filtro, e dá para juntar até 8: os atributos valem todos ao mesmo tempo, cada um com um valor mínimo opcional; entre os itens, basta ser um deles. Escolher um item base inclui as versões de build e os Únicos feitos dele. Há ainda filtros de tipo, raridade, classe que pode usar, faixa de nível, faixa de preço, moeda, encaixes e **Posso pagar**, que só mostra o que o ouro e os cristais do personagem pagam. Os filtros continuam ao fechar e abrir a janela, e **Limpar** tira todos. Com atributos escolhidos, cada linha mostra o valor deles no item. A ordem é por novidade, preço (ouro primeiro, porque as moedas não se comparam) ou nível. A compra pede um segundo clique em Confirmar, tira o ouro ou os cristais da bolsa e põe o item na mochila. Cristais no baú não contam. Enquanto a lista carrega aparece "Buscando...", e uma busca nova cancela a anterior.
- **Vender:** com a janela aberta, clique em um item da mochila (sem cadeado), escolha o preço e a moeda (ouro, ou uma essência ou gema, até o limite de 999) e anuncie. Dá para retirar o item enquanto ninguém comprou. Quando ele é vendido, o pagamento espera em **Receber**, mesmo que você esteja fora do jogo. Os cristais vão para o personagem que recebeu; os que passarem do limite dele continuam esperando.

O anúncio dura 7 dias. Depois disso ele some da busca, mas o item continua guardado até o dono retirar. Não há taxa. Por enquanto só equipamentos entram: essências, gemas e outras moedas não. `data/market.json` guarda o prazo, o limite de anúncios por conta, o preço máximo e o tamanho da página.

A arte é própria do projeto, desenhada por `tools/art/illustrated/generate_town.py`.

### Bolsinho

O Bolsinho é o companheiro de todos os personagens: uma bolsinha de couro com asas que flutua ao lado do herói. Ele busca sozinho o ouro, as essências e as gemas no chão a até 520 px do herói (quase a tela toda), voando a 750 px/s, e os entrega a ele, com o mesmo aviso de quando o herói pega. Depois, volta com o ícone do que pegou acima da cabeça. Ele não pega equipamentos, que continuam só com clique ou F, nem poções, que continuam coletadas ao passar perto. Uma essência ou gema que passou do limite fica no chão, e ele não tenta de novo até a próxima área. Com o herói morto, ele não busca nada. Parado, ele fica a 52 px do herói e só volta a voar quando o herói se afasta, para não tremer. Ele não tem corpo: não bloqueia tiros, não leva dano e não interfere no mouse. A mais de 900 px, por exemplo ao trocar de área, ele reaparece ao lado do herói. No co-op, cada jogador rola os próprios drops, então cada Bolsinho só busca os do próprio jogo, e os amigos não o veem. Os números ficam em `data/companion.json`, e o código em `LootCompanion` e `CompanionSprite`.

## Classes e atributos

`data/classes.json` define cada classe: valores base, crescimento por nível, atributos iniciais e atributo principal, que aumenta o dano total. `data/attributes.json` define o que cada ponto de atributo concede. Cada nível dá 4 pontos, até o nível máximo 100; depois dele vem o Paragon. `attackRange` acima de zero faz a classe lutar corpo a corpo. Itens, afixos, árvores e aparências têm `classId`: uma classe só encontra o que pode usar.

Cada classe pertence a uma família (`familyId` em `classes.json`; nomes em `data/class_families.json`). Hoje são o **Mago** (Elementalista, Ceifador e Necromante), o **Guerreiro** (Viking, Duelista e Guardião) e o **Arqueiro** (Saraivada, Peçonha e Atirador de Elite). O Elementalista é o antigo Arcanista (`classId` `arcanist`), com uma árvore só que junta o melhor do Piromante e do Tempestário; o Ceifador (`reaper`) usa magias de Morte, que amaldiçoam, e o Necromante (`necromancer`), magias de Veneno, que acumulam doses. Os três usam cajados e varinhas, e as aparências do Elementalista.

O Necromante ergue esqueletos com **Erguer Esqueletos** (`kind` `Summon`, em `MinionSpell` e `Minion`): `count` esqueletos que duram `duration` segundos, caçam inimigos a até 420 do esqueleto e 520 do herói, e golpeiam a cada `pulseInterval` segundos com o dano da magia, em raio `radius`. Sem inimigo por perto, eles voltam para perto do herói. Usar de novo troca todos. Eles recebem dano no lugar do herói (veja Esqueletos como escudo). O golpe passa pelo mesmo `StrikeWithin` das outras magias, então o veneno acumula e, no co-op, o dano conta uma vez, na partida de quem lançou; os amigos veem os esqueletos sem causar dano. O DPS mostrado conta todos os golpes de todas as invocações durante a duração.

**Tipos de invocação.** Erguer Esqueletos ergue tudo junto, sem gastar outro espaço de magia. Os tipos ficam em `data/minions.json`:

| Tipo | Como luta | Como liberar |
|---|---|---|
| Esqueletos | golpeiam de perto | vêm com a magia; o caminho Horda, os itens e o conjunto da Cripta somam mais |
| Arqueiros | flechas a até 300, em um inimigo por vez, com 50% do dano | **Arqueiros Sepulcrais** na árvore (nível 10), 1 por ponto, até 3, ou itens |
| Magos | orbe a até 260 que explode em raio 80, com 110% do dano, na metade do ritmo | **Magos da Cripta** na árvore (nível 24, depois de Legião), 1 por ponto, até 2, ou itens |

Os aprimoramentos da magia (Fúria Óssea, Ossos Explosivos, Garras Malditas) valem para todos os tipos, e todos contam para o estilo Legião. `MinionSquadPlanner` soma a magia, a árvore e os itens e monta os grupos (`SkillProfile.Squads`), que o combate, o DPS e a tela usam. A folha de quadros do arqueiro e a do mago saem de `tools/art/generate_minions.py`, a partir do Pixel Crawler - Free Pack.

**Pacto Eterno.** Passiva da árvore (nível 18, depois de Arqueiros Sepulcrais, até 5 pontos). Com 1 ponto, as invocações ficam até morrer e seguem o herói de um mapa para o outro com a vida que tinham; cada ponto dá +10% de vida a elas. Ela não aumenta o dano. As invocações acompanham o personagem na hora (`MinionSpell.FollowCharacterChanges`): trocar de item muda a força, tirar o item de +1 dispensa a que sobrou, e redistribuir os pontos da magia dispensa todas. Usar a magia de novo troca todas por novas, com a vida cheia.

**O que aumenta o dano das invocações.** A conta é a mesma das outras magias (`DamageFormula`): Dano do personagem x multiplicador da magia x bônus de Veneno x Dano de habilidade x **Dano das invocações**, mais o crítico do personagem. O Veneno vale para o herói e para as invocações; o Dano das invocações vale só para elas e multiplica à parte. A velocidade de ataque das invocações aumenta os golpes por segundo. A vida é uma parte da vida do herói, com a mesma redução de dano da armadura dele.

**Invocações na sala.** `MinionChannel` manda, a cada meio segundo, quais invocações de cada jogador estão de pé, e quem controla os monstros avisa o dono quando uma morre (`MinionKey`, `MinionRoster`).

**Atributos de invocação nos itens.** Saem nas armas de Mago e, com chance menor, nas peças que todas as classes usam: +1 esqueleto (arma, elmo e amuleto, a partir de Raro e nível 12), +1 arqueiro e +1 mago (arma e elmo, a partir de Raro e níveis 20 e 30), dano (arma e amuleto), velocidade de ataque (arma e anel) e vida das invocações (elmo e peito). O conjunto da Cripta dá preferência a eles. Só a classe com `commandsMinions` em `classes.json` os aproveita, então eles não entram nos conjuntos das outras, e aparecem na aba Ofensivo do Necromante.

**Contador de invocações.** Embaixo da barra de experiência, ao lado do nível, há um quadradinho por tipo, com quantos estão de pé e o limite (`4/5`). Ele aparece assim que a magia é aprendida e fica apagado sem nenhum de pé. Passar o mouse, ou tocar no celular, mostra os bônus (`MinionCounterBar`).

O Arqueiro luta à distância com arco, tem a Destreza como atributo principal e usa velocidade de ataque. A **Saraivada** atira várias flechas de uma vez e faz chover flechas; a **Peçonha** começa com o Arco Peçonhento e acumula doses de veneno; o **Atirador de Elite** atira mais devagar, com mais dano e crítico, e tem tiros fortes no inimigo mais forte por perto. Os arcos (Arco Curto, Arco de Caça, Arco Longo e Arco Peçonhento) são de duas mãos e têm `classId` `volley`, que vale para toda a família; os afixos de arco também ficam em `volley`. Uma magia de projétil com `count` maior que 1 atira em leque (`ProjectileSpell`), como o Tiro Múltiplo. As flechas do Arqueiro, tanto do ataque básico (`projectileLook: Arrow` na classe) quanto das magias com a tag `Arrow`, são desenhadas como flecha (`ArrowPainter`): madeira marrom, ponta de aço e penas claras quando o dano é Físico, e da cor do elemento quando têm veneno, morte ou outro efeito. A aparência **Patrulheiro do Ocaso** (`assets/skins/ranger`) é arte própria do projeto, desenhada por código no mesmo estilo da Duelista: capuz cor de ferrugem, colete de couro, braçadeiras e aljava com flechas nas costas. Os ícones dos arcos vêm dos arcos de madeira do Pixel Crawler - Free Pack. Arte própria do arqueiro e das flechas fica para depois.

Na criação de personagem, os botões **Mago**, **Guerreiro** e **Arqueiro** mostram as três especializações de cada família. Na criação, o jogador escolhe a especialização, que define os valores base, o atributo principal e a árvore inicial. O Guardião começa com Espada do Norte e Escudo de Carvalho (`startingShieldId`). As magias de escudo do Guardião somam parte da armadura ao dano (`armorDamageRatio` em `skills.json`): Golpe de Escudo, Escudo Arremessado e Investida do Escudo somam 100%, Retaliação 120%, Juízo dos Ancestrais 80% e Muralha de Escudos 60%. A conta fica em `DamageFormula.CalculateBase`, então dano real e DPS mostrado batem. A árvore do Viking ganhou o Grito de Guerra, o Totem Ancestral e a mestria Fúria Berserker; a do Guardião ganhou a Investida do Escudo, a Retaliação e a mestria Muralha Viva. Cada magia tem `tags` em `skills.json` que dizem o que muda o dano ou o ritmo dela: `Attack` ou `Spell` (exatamente uma), o elemento (`Physical`, `Fire`, `Ice`, `Lightning`, `Poison`, `Death`, `Arcane`), a forma (`Projectile`, `Arrow`, `Area`, `Melee`, `Chain`, `Duration`, `Movement`, `Buff`, `Minion`) e `Armor` para as que somam armadura ao dano. Magias `Attack` usam a velocidade de ataque e magias `Spell` a velocidade de conjuração: a velocidade não aumenta o dano, mas reduz a recarga de todas as magias com a tag e deixa usar mais vezes; nas poderosas, a redução de recarga também ajuda, e as que duram (como áreas e auras) não ficam mais curtas que a duração mais uma pausa mínima. Para balancear um grupo inteiro de uma vez, mude o `damageMultiplier` da tag em `data/skill_tag_balance.json` (por exemplo, `Attack` em 1.1 dá 10% a mais em todas as magias de ataque); os multiplicadores de todas as tags da magia se multiplicam, e a conta vale tanto para o dano real quanto para o DPS mostrado. A dica da magia mostra as tags. Ao carregar, o jogo avisa no console se uma magia estiver sem `Attack`/`Spell`, sem a tag do próprio elemento ou somando armadura sem a tag `Armor` (`SkillTagRules`).

Cada magia pode ter um `visual` em `skills.json` (`Axe`, `Arrow`, `Blade`, `Shield`, `Soul`, `Bone`, `Venom`), que dá a cara da classe: na Chuva de Machados caem machados girando, na Chuva de Flechas caem flechas, na Chuva de Adagas caem adagas, na Nevasca caem estacas de gelo, na Chuva de Almas caem almas e nas de veneno caem gotas (`SpellRain`); o Redemoinho do Viking mostra dois machados girando em volta do herói com rajadas de vento, em vez de um disco (`SpellArea`). O desenho de cada magia fica em `scripts/Combat/Visuals`: `SpellPainters` escolhe, pelo tipo, pelo `visual` e pelo elemento, quem desenha a área, a onda, o golpe em cone, o projétil ou o golpe à distância, e cada `IEffectPainter` desenha um deles a partir do tempo passado (`EffectMoment`). `SpellEffect` mostra os que duram pouco, com entrada e saída suaves. O fogo, o gelo, o raio, a fumaça e os cortes são animações quadro a quadro (`EffectSheets`), em `assets/effects/spells`. Cada folha tem uma linha por camada (fumaça, borda, cor e miolo) em branco, e o jogo pinta cada linha com a paleta do elemento, então as cores das aparências valem para tudo. O brilho, o anel, a fita e o risco ficam em `SoftMeshes`, e o raio com galhos, em `LightningShape`. Nos saltos, cópias transparentes do herói marcam o caminho (`LeapTrail`). Toda explosão de magia e todo acerto de flecha ou projétil perfurante tocam uma animação curta de impacto, escolhida pelo `visual` ou, sem ele, pelo elemento (`ImpactStyles`, `ImpactBurst`): corte, faísca de flecha, anel de escudo, alma, osso, veneno, fogo, gelo e raio. As animações saem das mesmas folhas de `assets/effects/spells`, na cor do elemento. São arte própria do projeto, geradas por código em `tools/art/spells` (Python 3 com `numpy`, `scipy` e `Pillow`): `python tools/art/spells/generate_spells.py`, ou com o nome de um grupo (`fire`, `ice`, `storm`, `mystic`, `steel`). No modo de menos clarões, os impactos ficam mais transparentes e sem o miolo claro, e nunca há mais de 30 ao mesmo tempo.

**Estilos de combate.** Cada especialização tem um estilo, com uma barra própria embaixo do quadro do herói. A forma de encher a barra é o jeito de jogar da classe. O estilo é da classe com que o personagem nasceu e não muda com árvores extras. Aparece na criação de personagem e no topo da janela de magias (K):

| Classe | Estilo | Como enche | O que dá |
|---|---|---|---|
| Elementalista | Convergência | alternar fogo, gelo e raio; repetir zera | +12% de dano por carga, até 3 |
| Ceifador | Almas | matar a até 230 de distância | +2% de dano e -2% de dano recebido por alma, até 10; de perto +30% de dano e cura por acerto, de longe -20% |
| Necromante | Legião | esqueletos de pé | -5% de dano recebido por esqueleto, até 6 |
| Viking | Cercado | inimigos a até 190 dele | +4% de dano e -4% de dano recebido por inimigo, até 8 |
| Guardião | Castigo | golpes recebidos ou bloqueados | a Retaliação gasta tudo e causa até +150% de dano |
| Duelista | Ritmo | acertar o mesmo rival | +6% de dano nele e +1,5% de bloqueio por ponto, até 10; depois de aparar, o próximo golpe é crítico |
| Saraivada | Cadência | cada inimigo acertado | até +45% de velocidade de ataque e das magias rápidas |
| Peçonha | Embalo | andar; parado esvazia | até +60% de força do veneno e +15% de movimento |
| Atirador de Elite | Mira | ficar parado; andar desfaz | até +30% nos tiros rápidos; um tiro poderoso gasta tudo e causa até +90% |

Os números ficam em `data/combat_styles.json` e as regras em `scripts/Players/Styles`, uma classe por estilo, sem depender do Godot (testadas em `CombatStyleTests`). O bônus entra no multiplicador do golpe (`HitPower`) ou da magia (`SkillProfile`) e passa pela `DamageFormula`. O DPS mostrado não conta o estilo, porque ele depende do que acontece na luta. A chance de bloqueio com o Ritmo vai até 60%. A provocação e os esqueletos mudam quem os monstros atacam na sala, então `ProtocolVersion` subiu para 25.

**Magias de perto.** `isCenteredOnCaster` em `skills.json` faz a magia cair onde o herói está, e não no cursor (Chuva de Machados, Totem Ancestral e Ragnarök). `targetRange` limita a que distância uma magia mirada chega. As armas arremessadas do Guardião e do Duelista voam pouco, e o Salto Esmagador do Viking não gasta Fúria: gera.

**Provocar.** Magias com `tauntSeconds` (Escudo Arremessado, Investida do Escudo e Muralha de Escudos) fazem o inimigo atacar o Guardião por alguns segundos, e os atiradores vêm para perto dele. Chefes e inimigos fixos ignoram. Na sala, quem abriu decide os alvos, então a provocação do convidado também vale.

**Esqueletos como escudo.** O inimigo que tiver um esqueleto mais perto do que o herói (até 220 de distância) ataca o esqueleto. A vida dele é uma parte da vida do Necromante (`minionHealthRatio`), com a mesma redução de dano. Chefes ignoram os esqueletos, e projéteis passam por eles. Na sala, os esqueletos do convidado perdem vida no computador de quem controla os monstros, que avisa o convidado quando um deles morre.

**Pressão contra quem luta de longe.** Inimigos corpo a corpo correm (`chaseSpeed` em `enemies.json`) quando o alvo está a mais de 230 (`chaseDistance`), sem passar de 245. Os atiradores atiram de mais longe, mais rápido e mais forte, e o Xamã das Brasas, no Ato 1, agora atira.

**Fúria do Viking.** Uma árvore pode ter um recurso próprio (`resource` em `skill_trees.json`); quem tem a árvore aberta ganha a barra dele embaixo do quadro do herói (`ResourcePool`, `ResourceBar`). A árvore Viking usa a **Fúria**: começa vazia, vai até 100, enche 5 a cada acerto do ataque básico e 1 a cada 1% de vida perdida, e depois de 3 s sem ganhar cai 8 por segundo. As magias do Viking gastam Fúria em vez de mana (`resourceCost` em `skills.json`): o Golpe Brutal gera 6 e o Salto Esmagador 5 por inimigo atingido (`resourceGain`), o Grito de Guerra gera 35 de uma vez (`resourceOnCast`), e as outras custam de 25 a 40. O **Ragnarok** fica por último na árvore, no nível 30: exige 50 de Fúria, gasta toda e ganha 1,2% de dano por ponto gasto (`consumesResource`, `damagePerResourceSpent`). O DPS mostrado do Ragnarok não conta esse bônus, que depende da Fúria na hora.

Todas as magias têm aprimoramentos; as novas seguem a árvore de uma magia do mesmo tipo (por exemplo, o Tiro Múltiplo segue a Lança de Gelo: Estilhaços, Ricochete e Bumerangue). O Erguer Esqueletos tem três caminhos próprios: **Horda** (dois esqueletos a mais, cada um 30% mais fraco), **Fúria Óssea** (os esqueletos atacam mais rápido) e **Ossos Explosivos** (os esqueletos explodem em veneno quando acabam ou são trocados). Armas e aparências servem para toda a família: um Guardião usa os machados e as espadas do Viking, e a página do item diz "Só para Guerreiro". Uma classe sem aparência própria usa as da família (o Guardião usa as do Viking).

A janela de magias mostra todas as árvores da família, com a da própria especialização primeiro. A própria árvore está sempre aberta. As outras são liberadas uma por vez pelas regras de `data/tree_unlocks.json`: a segunda ao vencer o chefe do ato 1 ou chegar ao nível 25, e a terceira ao vencer o chefe do ato 2 ou chegar ao nível 45. Vale o chefe vencido em qualquer dificuldade. Investir o primeiro ponto numa árvore liberada é o que a escolhe; até lá ela mostra "Liberada: investir aqui escolhe esta árvore", e as fechadas dizem o que falta. Redistribuir as magias desfaz a escolha. A regra fica em `SkillTreeAccess`. Saves antigos abrem com todos os pontos que já estavam em árvores da família, mesmo acima do limite; as magias que saíram das árvores devolvem os pontos.

`baseDamageReduction` em `classes.json` reduz todo dano recebido antes da armadura: as duas reduções se multiplicam. `lifeOnHit` e `lifeOnHitPerLevel` curam a cada inimigo atingido por golpe ou magia, sem contar dano contínuo. Hoje o Viking (10% de redução) e o Guardião (20%) têm os dois: 1 de vida por acerto, mais 0,15 por nível. O Duelista (14%) e o Ceifador (10%) têm só a redução. `skillDamageScale` em `classes.json` acerta o dano das magias de cada classe: 0,87 no Viking e 0,55 no Guardião, que têm o dano base mais alto (o Guardião ainda soma a armadura aos golpes de escudo), 0,92 na Saraivada, 1,12 no Elementalista e 1,2 no Necromante. A conta usa `CharacterSkills.CreateProfile`, então dano real, descrição e DPS mostram o mesmo valor.

Equilíbrio entre as classes: no mesmo nível, com arma comum e sem passivas, o dano que cada classe mantém com a magia principal (limitado pela mana) fica perto entre todas, e quem luta de perto aguenta mais. O Mago (Elementalista, Ceifador e Necromante) é a classe da mana: regenera 5 por segundo, contra 2,8 das outras, e tem o maior dano em grupo, mas a menor vida. O Guardião troca dano por defesa e fica um pouco atrás do Viking e do Duelista no dano contínuo. As classes à distância quase não apanham, então quem luta de perto mata o grupo em menos tempo.

Os números foram conferidos num simulador que põe cada classe contra 16 monstros e contra um elite sozinho, do nível 8 ao 100, com equipamento Raro. No nível 48, o tempo para limpar o grupo vai de 4,0 s (Duelista) a 6,7 s (Necromante). Antes ia de 3,8 a 7,8 s.

`speedStat` em `classes.json` diz qual velocidade a classe usa: o Arcanista usa velocidade de conjuração; o Viking e o Duelista, velocidade de ataque. Só essa velocidade acelera o ataque básico e as magias Rápidas. A outra, vinda de qualquer item, não tem efeito e não aparece como melhora na comparação. Armas de classe só sorteiam a velocidade da própria classe. Anéis, amuletos e outros itens gerais podem ter as duas. A Destreza só aumenta a chance de crítico; ela não dá velocidade. O ataque básico do Arcanista começa em 1,6 por segundo (`attacksPerSecond` em `classes.json`) e só fica mais rápido com velocidade de conjuração. Cajados e varinhas salvos com velocidade de ataque passam a ter velocidade de conjuração ao carregar o save ou o baú.

O Duelista luta de perto com espada leve, tem a Destreza como atributo principal e fica entre o Viking e o Arcanista: menos vida e pouca redução de dano base (14%), mas mais velocidade de movimento, ataque e crítico. Sua árvore é a Duelista (saltos, estocadas, críticos e defesa), que junta o melhor das antigas Lâmina Cintilante e Esgrima. A Chuva de Adagas, o Redemoinho de Aço, o Círculo de Duelo, o Vórtice de Lâminas e o Fôlego saíram da árvore. O Golpe Cintilante (`kind` `Flicker`, em `FlickerSpell`) ataca o inimigo mais perto do herói, até 280 de distância (`targetRange` em `skills.json`), só se ele estiver na tela e com caminho livre: parede, lava e água bloqueiam, e a área do golpe também não passa por elas. Sem inimigo ao alcance, golpeia em volta do herói. O herói salta de verdade até o lado do alvo, fere quem estiver ao redor dele e termina a sequência ali: não volta ao ponto inicial. Ele se move com colisão, então não atravessa parede nem para fora do mapa, e deixa um borrão (`FlickerTrail`): cópias translúcidas dele ficam no caminho de cada salto e somem aos poucos, mesmo depois que ele chega. Quando repete golpes no mesmo alvo, ele salta em volta dele, de um lado para o outro, a 40 de distância, e o último golpe volta ao lado em que chegou, para usar a magia em seguida não balançar a tela. Se houver um golpe só e ele já estiver a 45 do alvo, ou se o outro lado estiver bloqueado, golpeia sem sair do lugar. Durante os saltos não anda, não ataca nem usa outras magias, e leva dano normalmente. O caminho Cintilar em Cadeia dá um golpe a mais por nível: os golpes insistem no mesmo alvo até ele morrer ou sair do caminho livre e só então saltam para o inimigo vivo mais perto do herói; se não houver mais nenhum, o golpe acaba antes. Os golpes ferem sem explosão (`StrikeReachable`) e só o último mostra um círculo. O Rastro de Lâminas sai de onde o herói termina, e a Guarda Alta o protege ao terminar.

A câmera é fixa no herói, com uma única exceção: durante o Golpe Cintilante, ela tem uma zona de folga (`PlayerCamera.FollowLoosely`). Enquanto o herói salta dentro da folga, ela não se mexe; quando ele sai, ela desliza sem tranco até ele voltar à folga; no fim, assenta no herói (`Settle`) e volta a ser fixa. A luz do herói desliza junto com a câmera, para a tela não piscar. Os números ficam no bloco `flicker` da magia, em `data/skills.json`:

| Campo | Valor | O que faz |
| --- | --- | --- |
| `jumpInterval` | 0,25 | Segundos entre um golpe e o próximo |
| `jumpSeconds` | 0,12 | Duração de cada salto |
| `recoverySeconds` | 0,25 | Depois do último golpe, tempo sem atacar nem usar magias; já dá para andar |
| `cameraSlack` | 110 | Raio da folga, em pixels do mundo |
| `cameraGlideSeconds` | 0,2 | Suavidade da câmera: maior é mais lenta e macia |
| `cameraMaximumSpeed` | 900 | Velocidade máxima da câmera, em pixels por segundo |
| `trailSeconds` | 0,3 | Segundos até cada cópia do borrão sumir |
| `trailOpacity` | 0,35 | Opacidade inicial de cada cópia do borrão |

No co-op, os amigos veem o herói na posição real depois de cada salto, pela mensagem de movimento que já existia; o dano conta uma vez, na partida de quem lançou.

Para criar outra classe, acrescente linhas em `classes.json`, `items.json`, `skins.json`, `skill_trees.json`, `skills.json`, `passives.json` e `augments.json`, além de `affixes.json` e `uniques.json` para os afixos e únicos da classe.

## Personagens

Depois do login ou de **Jogar offline**, o jogo abre a tela de personagens. Cada um tem o próprio save. No offline, excluir renomeia o arquivo para `.json.excluido`, então dá para recuperar. No online, o personagem some da lista e fica arquivado no banco, com limite de 12 por conta.

## Magias

As janelas ficam em duas áreas: o inventário sempre à direita e uma janela principal à esquerda (personagem, baú, mercadora, bancada, sala de amigos, aprimoramentos ou mapa do mundo). Abrir uma janela da esquerda fecha a que estava lá, e assim nada fica por cima do inventário. O mapa do mundo e os aprimoramentos são largos demais para dividir a tela, então fecham o inventário ao abrir (e abrir o inventário fecha os dois). A regra fica em `ExclusiveWindowGroup` e em `Hud.ArrangeWindows`. As janelas da esquerda ficam sempre dentro da tela, centradas na altura e com 8 de margem. Personagem, aprimoramentos e mapa do mundo ficam centrados no espaço livre: a tela inteira, ou o que sobra à esquerda do inventário aberto. Baú, mercadora, bancada e sala ficam colados à esquerda. As janelas nunca mudam de tamanho; se uma não couber ao lado do inventário, ela fica o mais perto possível, sem sair da tela. A conta fica em `WindowLayout` e refaz a posição ao abrir a janela, ao mudar o tamanho dela ou da tela e ao abrir ou fechar o inventário.

**Tamanho das janelas.** A área lógica do jogo tem no mínimo 1280x720 em qualquer monitor e em qualquer tamanho de interface, então toda janela precisa caber em **1264x704** (com a margem de 8), no pior caso: nível 100, bolsa cheia e textos longos. As janelas da esquerda precisam caber também ao lado do inventário, em 792 de largura. Elas não encolhem para caber: tire altura do conteúdo ou use rolagem. Dois cuidados evitam janelas esticadas: texto com quebra automática precisa de `CustomMinimumSize` na largura, e listas refeitas precisam de `RemoveChild` antes do `QueueFree`.

A janela do personagem (C ou K) mostra tudo junto. À esquerda ficam os atributos, com o efeito de cada um ao passar o mouse, e embaixo os status em abas **Base**, **Ofensivo** e **Defensivo**. À direita ficam as builds e as árvores de magia da família da classe. O botão **+** ao lado de uma magia abre os aprimoramentos, e **Voltar** retorna à janela. A janela fica em `CharacterWindow`, montada a partir de `CharacterAttributeList`, `CharacterStatSheet` e `SkillTreeBoard`.

Cada personagem tem 3 **builds** salvas, nos botões 1, 2 e 3 em cima das árvores. Uma build guarda pontos de magia, aprimoramentos, atributos e atalhos da barra; o que muda na build ativa é salvo nela sozinho. A troca só funciona na cidade. O campo ao lado renomeia a build ativa (Enter), e **Copiar para** copia a build ativa para outro espaço. Os pontos ganhos ao subir de nível valem para todas, e redistribuir afeta só a ativa. Saves antigos abrem com a build atual no espaço 1 (`Builds` e `ActiveBuildIndex` no save do personagem; não vão pela rede).

`data/skill_trees.json` define as árvores de cada classe: posição, nível exigido e magia anterior. `data/skills.json` traz as magias ativas, `data/passives.json` as passivas e `data/augments.json` os aprimoramentos: quatro caminhos por magia, cada um com uma `SkillTransformation` que muda o comportamento. Cada nível dá 1 ponto de magia e 1 de aprimoramento. Uma magia vai até o nível 20, limitada a 5 + nível do personagem / 3 (`SkillBook`).

Cada magia tem `pace` em `skills.json`: `Quick` (Rápida) ou `Powerful` (Poderosa). Nas Rápidas, a velocidade da classe encurta a recarga: `recarga / (1 + velocidade)`, com bônus de até 100%, então a recarga cai no máximo pela metade. As Poderosas não aceleram com a velocidade. A conta fica em `SkillProfile` e vale para a recarga real, a barra de ações e o DPS das dicas. Conjurar mais rápido também gasta mana mais rápido. A **Redução de recarga** dos itens encurta só a recarga das Poderosas: `recarga × (1 − redução)`, com limite de 40% somando todos os itens (`maximumCooldownReduction` em `data/stat_limits.json`). Ela aparece a partir de Raro em elmo, amuleto, anel e arma, com 3% a 8% por item (`minimumRarityId` em `data/affixes.json`). Magias com duração nunca ficam ativas o tempo todo: a recarga reduzida não fica menor que a duração + 2 s (`minimumDowntimeSeconds`). Esquiva, poções e portal não mudam. A janela do personagem mostra o total na aba Ofensivo e avisa quando chega ao limite.

Itens podem dar **nível nas magias**: +1 em todas (só Lendário e Profano, em amuleto, elmo e arma) ou +1 a +2 nas de um elemento (a partir de Raro; Fogo, Gelo e Raio para o Arcanista e Físico para o Viking e o Duelista). Armas com elemento só recebem o bônus geral ou o do próprio elemento. O bônus só vale para magias com pelo menos 1 ponto, passa do nível 20 e não conta para passivas nem aprimoramentos; bônus de vários itens somam. Dano, custo de mana, descrição e DPS usam o nível com bônus, e a árvore mostra `14+3` em verde. Redistribuir devolve só os pontos investidos. A conta fica em `CharacterSkills.CreateProfile` e `CharacterStats.GetSkillLevelBonus`.

Uma passiva pode ter `maximumRank` menor que 20. Cada efeito de passiva soma `baseValue` com `valuePerRank` vezes o nível, até `maximumValue`. Ao carregar o save, pontos acima do nível máximo de uma passiva, ou numa passiva que agora exige nível maior que o do personagem, voltam para o personagem.

A Combustão exige nível 30 e tem 4 níveis: 5% de chance de explodir por nível, até o teto de 40%, sempre com 100% do dano do jogador. O teto vale para os níveis que vierem de bônus de item. A explosão não gera outra explosão em cadeia, e o DPS das dicas não conta com ela.

O Manto Ígneo tem o caminho **Manto Perpétuo** (`Perpetual`): usar liga a aura e usar de novo desliga, e segurar a tecla não fica ligando e desligando. Ligada, ela não tem duração nem recarga, gasta mana por segundo (`sustainManaPerSecond` em `skills.json`, 4/s, reduzido pelos aprimoramentos de mana) e cada pulso causa 60% do normal (`sustainDamageRatio`). Por dentro, o jogador renova a aura a cada 4 pulsos (2 s) e paga a mana desse trecho, então os amigos no co-op veem a aura pelo mesmo caminho das outras magias. Sem mana, ela desliga com aviso; desliga também ao morrer e ao trocar de área. Desligar espera o trecho atual acabar antes de poder ligar de novo, para nunca acumular duas auras. A barra de ações mostra **ON** enquanto ela está ligada.

**Caminhos combinados.** Cada magia aceita até 2 caminhos ativos (`TransformationRules.MaximumActivePaths`), e os dois funcionam juntos: por exemplo, a Bola de Fogo com Fogo Ricochete e Rastro Infernal explode, salta para outros inimigos e deixa o chão em chamas. Com 2 caminhos ativos, os outros ficam travados até usar **Redistribuir esta magia**, e a janela mostra `Caminhos: 1/2`. Alguns pares não se combinam e ficam travados um pelo outro: Estocada e Giro, Bifurcação e Concentrado, Companheiro e Caçador, e Manto Perpétuo e Supernova. A contagem e a força de cada caminho (`TransformationCount` e `TransformationPower`) contam só os pontos do próprio ramo (`AugmentBook.FindActiveTransformations`), e o perfil da magia guarda a lista em `SkillProfile.Transformations`. Os caminhos de efeito valem para qualquer tipo de magia e ficam em `ImpactEffects`: no ponto do impacto, **Fragmentos** (`Cluster`), **Chão em chamas** (`ScorchedGround`), **Projéteis em roda** (`RadialShards`) e **Atração** (`Pulling`); em cada inimigo atingido, **Estouro** (`BurstingTargets`), **Lentidão** (`Slowing`), **Atordoamento** (`Stunning`) e **Maldição** (`Cursing`, o inimigo recebe mais dano). Projéteis perfurantes aplicam os efeitos do impacto e o Ricochete ou os Estilhaços só no primeiro inimigo, e continuam atravessando. **Leque** (`Barrage`) dispara mais projéteis, cada um mais fraco. Saves antigos abrem normalmente: os pontos em aprimoramentos que mudaram de nome voltam para o jogador.

`data/augment_tiers.json` define em que nível do personagem cada ponto de aprimoramento libera, pela posição do nó: 5, 10 e 15 no primeiro, 20 no caminho, 30, 60 e 90 nas pontas. A regra vale para toda magia, inclusive as novas.

Cada `SkillKind` tem um conjurador em `scripts/Combat/Spells`. `DamageFormula` é usada tanto pelo dano real quanto pelo DPS das dicas.

## Boneco de treino

Toda cidade tem um boneco isolado na praça e, ao sul, um campo com 12 bonecos e o DPS somado do grupo. A medição zera após 10 s sem receber dano. Na cidade as magias não gastam mana.

## Idiomas

O jogo tem português e inglês. A escolha fica no login, na tela de personagens e em **Esc > Configurações**; dentro do jogo, o botão **Aplicar** volta para a tela de personagens, onde tudo já abre no idioma novo. A opção fica em `settings.json`, em cada computador. Numa sala, cada jogador vê o próprio idioma.

O português é o texto original, no código e nas tabelas, e também a chave da tradução:

- **No código**, todo texto que aparece na tela passa por `Localize("...")` ou `Localize($"... {valor}")`. Em listas fixas (`static readonly`), marque com `Localizable("...")` e chame `Localize` na hora de mostrar. Uma constante de cor fica fora: `$"[color=#{Cor}]{Localize("texto")}[/color]"`.
- **Nas tabelas** de `data/`, `TableLocalizer` traduz os campos de texto (`name`, `description`, `lore`...) ao carregar.
- **Nas cenas**, o próprio Godot traduz os textos dos nós.

As traduções ficam em `data/translations_en.json` (código e tabelas) e `data/translations_en_scenes.json` (cenas). Texto sem tradução aparece em português, sem erro. Para ver o que falta, rode com Python 3:

```powershell
python tools/localization/check_translations.py
```

Com `--missing faltando.json`, ele grava a lista para preencher. Na busca de itens, valem as palavras dos dois idiomas; no mercado online, isso vale para os anúncios criados depois que o servidor for atualizado.

## Arte em alta resolução

Todo o jogo usa um só estilo: desenho liso, com contorno escuro e sombreado, igual ao das aparências, das armas e dos ícones. Há dois caminhos.

**Desenhado por código** (Python 3 com `cairocffi`, `numpy`, `scipy` e `Pillow`; rode dentro de `tools/art/illustrated`):

| Comando | O que gera |
|---|---|
| `python generate_terrain.py` | Materiais do chão em `assets/terrain` (grama, areia, neve, tijolo, calçamento, rocha, lava) |
| `python generate_scenery.py` | Árvores, arbustos, pedras, cristais, plantas, túmulos e armas do cenário. Aceita nomes, como `trees/ rock`. As cores de cada bioma vêm de `color_references` |
| `python generate_town.py` | Casas, barracas, bancada, fonte, waypoint, baú, boneco de treino, tocha, caverna e portais dos chefes |
| `python villagers.py` | Moradores, com as partes e cores de `data/villagers.json` |

Os arcos (`tools/art/generate_bows.py`) e os Strongbox (`tools/art/generate_strongbox.py`) seguem o mesmo caminho.

**Redesenhado a partir do pixel art:** monstros, chefes, golpes, poções e mapa do mundo são refeitos em resolução 4 vezes maior por `tools/art/high_resolution/redraw_pixel_art.py`, com a rede Real-ESRGAN (Xintao Wang, licença BSD de 3 cláusulas, baixada na primeira execução), que devolve as cores originais. Os originais ficam em `tools/art/pixel_originals`, com o mesmo caminho de `assets`. **Não edite o PNG de `assets` desses desenhos:** mude o original e gere de novo (`torch`, `numpy`, `opencv-python` e `Pillow`), com `python redraw_pixel_art.py orcs/`, por exemplo.

**Chão.** O terreno é uma imagem só por mapa, sem blocos. `TerrainPainter` monta um mapa de células (mata, calçamento, lava) e `assets/shaders/terrain.gdshader` pinta os materiais, com bordas curvas, barranco, contorno e sombra da parede; `liquid.gdshader` cuida da lava, que se move devagar. Os materiais e cores de cada lugar ficam em `data/terrains.json`, e cada zona aponta para um com `terrainId`. A colisão continua por célula, em `CollisionGrid`, invisível.

`ArtResolution.SpriteDensity` diz quantos pontos da imagem valem 1 ponto do desenho. O código divide a escala por ele, então `scale` em `enemies.json` e `propScale` em `sceneries.json` continuam valendo o mesmo e a área de acerto não muda. Nas cenas (`.tscn`) e na aparência Clássica, a escala já está dividida por 4. Desenho novo precisa de `mipmaps/generate=true` no `.import`, para não serrilhar com o zoom afastado.

## Aparências

`data/skins.json` lista as aparências e as cores de elemento de cada uma, que valem para magias, ataque e ícones. As duas aparências do Duelista têm arte própria, desenhada para o jogo no mesmo estilo do Viking: espadachim de cabelo preso, casaco escuro longo, camisa clara, ombreira de metal e capa. Lâmina Errante tem cabelo loiro e capa verde; Sombra Gélida, cabelo prateado, casaco azul-escuro e capa azul. Ficam em `assets/skins/duelist_blade` e `assets/skins/duelist_shadow`. As cores físicas delas são escuras e sem branco (violeta e azul acinzentado), também para evitar clarões fortes. A troca fica na aba **Aparências** da janela de cosméticos. Uma aparência com `skillFolder` usa os ícones de magia dessa pasta no lugar dos normais, nas magias do elemento com cor própria; o Arquimago tem só os de fogo, e uma magia sem ícone na pasta usa o normal.

Todas as aparências animadas são desenhadas por `tools/art/characters`, com o mesmo traço e em cinco vistas. As folhas de antes ficam em `tools/art/directional_references` e `tools/art/skin_references`, só como referência.

**Braços, arma e escudo.** O corpo é desenhado sem braços. O jogo monta os braços por cima, dobra o cotovelo e prende a arma no punho, então ela acompanha a mão parado, andando e atacando. Marretas, machados grandes e o arco usam as duas mãos (o arco, só no ataque: uma mão segura e a outra puxa a corda e solta a flecha). O escudo equipado aparece no outro braço e vai para a frente nas magias de escudo. No golpe, a mão faz um arco curto na frente do corpo e o punho gira a arma; de costas, a arma passa por trás do herói. Nas diagonais de frente, o ombro mais distante fica atrás do peito. Os amigos veem o seu escudo no co-op.

- `data/weapon_grips.json`: `holds` é a pose de cada tipo de arma e `grips` diz, para cada textura, o ponto do cabo que vai na mão, a segunda mão e a ponta. Arma nova precisa de uma linha; um teste confere. `isUpright` mantém cajado e varinha erguidos ao conjurar, `isOffHanded` põe a arma na mão mais distante e `string` é a corda do arco, desenhada pelo jogo. `bowStances` é a pose do tiro em cada vista (0 frente, 1 diagonal da frente, 2 lado, 3 diagonal de costas, 4 costas): `bowX`/`bowY` e `pullX`/`pullY` são as duas mãos, contadas do meio dos ombros, `angle` é a inclinação do arco, `isEdgeOn` usa o arco visto de frente (`bow_*_front.png`, uma linha vertical), `bowElbow`/`pullElbow` o lado dos cotovelos, `bowShoulder`/`pullShoulder` o quanto cada ombro gira e `restAngle`/`restShift` o arco parado. Os arcos sem corda saem de `python tools/art/characters/bows.py`.
- `data/skin_rigs.json`: posição dos ombros em cada quadro. É gerado, não edite.
- `arms.png`: peças do braço. `portrait.png`: retrato da janela de personagem e dos Cosméticos.

Para gerar de novo (Python 3 com Pillow): `python tools/art/characters/generate_characters.py`, ou com o id de uma aparência. Para conferir sem abrir o jogo: `python tools/art/characters/preview.py viking_raider build/previa axe_iron`, que grava uma folha com as vistas, uma folha com o golpe quadro a quadro e um GIF andando.

**Agente de arte.** `.claude/agents/artista-de-personagens.md` é um agente do Claude Code só para desenho e movimento dos heróis, com as regras em `.claude/skills/arte-de-personagem`. Peça, por exemplo: "use o artista-de-personagens para criar uma aparência nova do Viking".

**Aparências por classe.** Cada família tem três aparências próprias, além das que já existiam:

- Mago: Astrônomo da Meia-Noite, Druida do Bosque e Arauto do Vazio.
- Guerreiro: Paladino do Sol, Ronin Carmesim e Cavaleiro Dracônico.
- Arqueiro: Sentinela Élfica, Corvo da Noite e Nômade das Dunas.

As três especializações de uma família usam qualquer aparência dela; `classId` diz a família, e a primeira da lista é a `titleSkinId` da especialização. Todas estão liberadas. Para exigir uma conquista, acrescente `unlock`, `amount` e `targetId` em `data/skins.json`, com os mesmos valores das auras.

Essas nove são arte original do projeto. O primeiro desenho, de frente e costas, está em `tools/art/heroes` e serve de referência: `python tools/art/heroes/generate_heroes.py` grava em `build/heroes`, sem mexer no jogo. As folhas usadas no jogo, em 8 direções e com braços soltos, saem de `tools/art/characters`, como as outras.

### Cosméticos

Enfeites que não mudam dano, defesa nem drop. O botão **Cosméticos** da janela de personagem (C) abre cinco abas, **Aparências**, **Auras**, **Bolsinho**, **Títulos** e **Mouse** (só no PC), que mostram cada opção e, nas bloqueadas, o que falta fazer. A escolha fica no personagem (`SkinId`, `AuraId`, `CompanionOutfitId` e `TitleId`); saves antigos abrem sem enfeite, com os que já mereceram liberados. As regras de liberação ficam em `Wardrobe`, iguais para os quatro tipos.

**Roupas do Bolsinho** (`data/companion_outfits.json`): Couro (a de sempre), Do Bosque, Marujo, Agasalhado, Fagulha e Noturno (chefes dos atos 1 a 5), Diabrete (vencer o Inferno) e Real (Paragon 25). Cada uma troca as cores e tem um acessório próprio, desenhado por código em `CompanionSprite`. Os amigos não veem o seu Bolsinho, como antes.

**Ponteiros do mouse** (`data/cursors.json`): Adaga de Ferro (a inicial), Garra Ancestral, Fragmento do Portal e o padrão do computador. Todos liberados. A escolha fica nas configurações do computador, então vale para todos os personagens e já aparece no login. `MouseCursor` ajusta o tamanho à janela e usa a versão brilhante sobre o que dá para clicar. Ao clicar, o ponteiro aperta enquanto o botão estiver pressionado e solta uma faísca curta na cor dele (`ClickEffect` e `ClickSpark`). Para criar outro, some um modelo em `render_cursors.py`, uma cor em `compose_crypt.py` e uma linha na tabela, com a ponta no mesmo lugar:

```
python tools/art/ui/crypt/render_cursors.py --output build/cursors
python tools/art/ui/crypt/compose_crypt.py --cursors build/cursors
```

**Títulos** (`data/titles.json`): o escolhido aparece no quadro do herói, no lugar do nome da classe, e no nome que os amigos veem no co-op. São onze: Apaga-Brasas, Fôlego de Maré, Quebra-Inverno, Martelo da Forja e Quem Viu a Noite (atos 1 a 5), Insone (Pesadelo), Íntimo do Inferno (Inferno), Costura-Fendas (Fenda 10), Sem Relógio (Fenda 20), Lenda Viva (Paragon 50) e Quatro Vezes Atormentado (quatro Selos).

| Aura | Como liberar |
|---|---|
| Brasa Viva, Sopro das Marés, Véu do Inverno, Pulso da Forja, Coroa do Eclipse | Vencer o chefe dos atos 1 a 5 |
| Fogos do Pesadelo, Selo do Inferno | Vencer o Pesadelo e o Inferno |
| Fragmentos da Fenda, Horas Partidas | Vencer a Fenda 10 e a 20 |
| Última Luz | Paragon 10 |
| Quatro Selos | Os quatro Selos do Tormento |

São desenhadas por código (`AuraSprite`), em duas camadas: uma atrás e outra na frente do herói. Todas têm a mesma base, para dar para ver de longe que o herói usa uma aura: uma névoa suave na cor dela atrás do corpo, brilho e anel no chão e contorno escuro nos desenhos, que mantém a aura legível em piso claro ou escuro. Os movimentos são lentos, sem piscar, sem somar luz e sem clarear a tela, por conforto visual. Lista, cores e requisitos ficam em `data/auras.json`. No co-op, os amigos veem a sua aura, então `ProtocolVersion` subiu para 24.

## Chefes

Cada chefe combina ações de `scripts/Enemies/BossActions` em um padrão de `scripts/Enemies/BossPatterns`. Os perigos de arena ficam em `scripts/Combat/Hazards`.

### Chefes dos atos

Cada chefe dos atos tem uma ideia própria, que muda a cada terço da vida. Os números ficam em `data/bosses.json`.

**Ignaroth, o Devorador de Brasas** (ato 1), a fera faminta:

- **Investida:** marca o caminho no chão e corre. Se bater em um pilar, fica atordoado por 3,2 s, tomando 50% a mais de dano. Da fase 2 em diante faz duas ou três seguidas e deixa fogo por onde passa, por 6 s.
- **Baforada:** varre um arco com fogo por 2,1 s. O pilar bloqueia o fogo. Na fase 3 varre duas vezes, indo e voltando.
- **Fome:** vai para o centro e puxa de 3 a 5 Brasas Vivas (`ember_crystal`), junto com os heróis. Cada brasa que ele come cura 4% da vida, sem voltar de fase, e deixa a investida 10% mais rápida (até 40%). Se todas forem apagadas antes, ele perde esse bônus e fica 4,5 s exposto.

**Morvanna, a Mãe das Marés** (ato 2), a caçadora da água:

- **Mergulho:** some na água e nada até o herói. Só a mancha e as ondas mostram onde ela está. Sobe com uma explosão marcada 0,8 s antes, de uma a três vezes conforme a fase, e na última encalha: 3,2 s tomando 50% a mais de dano. Mergulhada, continua tomando dano normal.
- **Tentáculos:** marcam o lugar de cada herói, várias vezes seguidas. Quem for pego fica preso por 1,1 s.
- **Água subindo** (fases 2 e 3): a água entra por um lado e cobre 60% da arena, com o limite tracejado. Machuca e deixa lento. Na fase 3, depois sobe pelo lado oposto.
- **Maré alta** (fases 1 e 3): paredes de água com uma abertura. **Redemoinho** (fase 2): puxa para o centro e explode.

**Eiravel, a Rainha do Inverno** (ato 3), o frio que acumula:

- **Frio:** a luta toda, um anel em volta do herói enche em 15 s longe do fogo. Cheio, congela por 1,8 s e machuca. Perto de uma das quatro fogueiras ele esvazia em 1,6 s.
- **Prisão de Gelo** (`ice_mirror`): congela fogueiras, até uma, duas ou três conforme a fase. Quebrar o gelo acende de novo. Sempre sobra uma acesa.
- **Nevasca:** por 6,5 s o frio sobe 2,6 vezes mais rápido. No fim ela se cansa e fica 3 s tomando 50% a mais de dano.
- **Olhar Glacial:** só quem está atrás de um pilar escapa. Depois dele, ela fica exposta por 1,4 s. **Lanças de gelo:** linhas que cruzam a arena onde o herói está.

**Vulkhar, o Coração da Forja** (ato 4), a máquina que superaquece:

- **Calor:** enche em 22, 18 ou 14 s conforme a fase, aparece na barra do chefe e deixa Vulkhar até 50% mais rápido. Em 100% o chão derrete por onde ele passa.
- **Tanques de água:** são quatro. Com 30% de calor ou mais, atrair Vulkhar para um tanque cheio zera o calor, interrompe o ataque e racha a armadura: 5 s tomando 50% a mais de dano. O tanque leva 18 s para encher de novo.
- **Martelada:** abre rachaduras na direção do herói, que ficam pegando fogo por 4,5 s. Uma por golpe na fase 1, duas na 2 e três na 3. Mais quente, bate mais rápido.
- **Corrente:** quem estiver na linha é puxado até ele, e logo depois vem uma explosão em volta.
- **Fornalha aberta** (fases 2 e 3): o fogo sai em um anel, e o lugar seguro é colado nele. Na fase 3 alterna: colar, afastar e colar.

**Umbrael, o Eclipse Eterno** (ato 5), o dono da sua sombra:

- **Sombra viva:** a sombra de cada herói refaz o caminho dele com 1,5 s de atraso e fere ao encostar. Na fase 3 são duas. Cada jogador vê só a própria sombra.
- **Lanternas:** duas lanternas acendem depois de 3 s e se revezam, 2,6 s acesas cada uma. Se a sombra passar por uma acesa, ela queima e Umbrael fica 5 s tomando 50% a mais de dano. Sem queimar em 13 s, a sombra some e não há abertura. No co-op basta uma sombra queimar.
- **Passo sombrio:** ele some, aparece de um lado do herói e corta em linha até o outro lado. São 3, 4 ou 5 cortes conforme a fase.
- **Espiral de sombras:** quatro braços de círculos nascem no chefe e giram para fora. Na fase 3 são duas seguidas, a segunda para o outro lado.
- **Eclipse** (abre as fases 2 e 3): a arena escurece e três círculos de luz aparecem. Quem estiver fora da luz no fim do aviso leva um golpe muito forte. As luzes mudam de lugar a cada onda: duas na fase 2 e três na fase 3. O primeiro aviso dura 3,4 s e os outros, 2,2 s.

Os dez chefes, os cristais, os espelhos de gelo e os esporos são desenhados por `tools/art/illustrated/generate_bosses.py`, com a mesma caneta vetorial dos moradores (`pen.py`): `cd tools/art/illustrated` e `python generate_bosses.py gorrak` (sem nome gera todos; precisa de `cairocffi`). Cada chefe tem quatro animações de 8 quadros (parado, andando, atacando e caindo), definidas pela pose em `boss_pose.py`. As folhas ficam em `assets/bosses` (`sheetPath` e `density` em `data/enemies.json`) e a figura parada, em `assets/sprites`. O gerador antigo, abaixo, só vale para o tentáculo e a lanterna.

Os chefes e lacaios de arte própria são gerados por `tools/art/generate_bosses.py`, com cada parte do corpo sombreada como volume iluminado do alto à esquerda (`tools/art/shaded_shapes.py`): Ignaroth (obsidiana com veios de lava, chifres e boca em brasa), Vulkhar (golem de ferro e latão com fornalha no peito, agora com arte própria em `forge_heart.png`, sem o tom vermelho emprestado do Ignaroth), Morvanna (cabeça de espinhos de coral, olhos dourados e tentáculos com ventosas), Eiravel (coroa de gelo, cabelo escuro, vestido com pregas e geada), Umbrael (manto escuro, rosto vazio e coroa dourada) e as peças das lutas: cristal da Brasa Viva, tentáculo, reflexo de gelo e lanterna sombria. As feras próprias (`assets/pixel_crawler/beasts`) ganham volume com `tools/art/shade_beasts.py`, que sombreia cada quadro pela distância até a borda, com luz puxada para o amarelo e sombra para o roxo, sem mudar a silhueta nem a animação; as folhas originais ficam em `tools/art/beast_references`.

## Sons e música

O áudio fica em `assets/audio`: efeitos em `effects/` e músicas em `music/`. A tabela `data/audio.json` liga cada som aos arquivos e define volume (dB), vozes ao mesmo tempo (`maximumVoices`), intervalo mínimo entre dois toques (`minimumIntervalSeconds`) e variação de tom (`randomPitch`). Cada som pode ter várias variações, sorteadas sem repetir a anterior.

| Som | Quando toca |
|---|---|
| `attack_swing`, `attack_bow`, `attack_magic` | Ataque básico: corpo a corpo, arco ou orbe |
| `hit`, `hit_critical` | Acerto em monstro (dano por tempo não toca) |
| `enemy_death`, `player_hurt` | Monstro morre, herói leva dano |
| `spell_<elemento>` | Magia, pelo elemento dela (arcano, fogo, gelo, raio, morte, veneno e físico). Magias que ficam ligadas não tocam a cada renovação |
| `drop_item`, `drop_legendary`, `drop_unique`, `drop_profane` | Item cai no chão. Raridade sem som próprio usa `drop_item`. Itens escondidos pelo filtro de loot não tocam |
| `potion`, `level_up` | Poção bebida, nível ganho |

A música troca pelo tipo de zona (`town`, `hunt` e `boss`), com transição suave de 2 segundos, e repete sem emenda.

Há três canais de volume, cada um com o seu controle em Configurações: geral, música e efeitos (`AudioChannel`). Os barramentos `Music` e `Effects` são criados em `AudioBuses` ao abrir o jogo, sem mexer no `project.godot`. O de efeitos tem compressor e limitador, e o geral tem limitador, para muitos acertos juntos não estourarem. O limite de vozes e o intervalo mínimo de cada som ajudam no mesmo sentido. Saves de configuração antigos abrem com música em 60% e efeitos em 80%.

O código fica em `scripts/Audio`. Os sons são gerados por código com `tools/audio/generate_audio.py` (Python 3 com numpy e scipy, e ffmpeg com libvorbis). Para mudar um som, edite `tools/audio/effects.py` ou `tools/audio/music.py` e gere de novo:

```powershell
python tools/audio/generate_audio.py
python tools/audio/generate_audio.py hit town
```

O segundo comando gera só os sons e músicas com esses nomes.

## Estrutura

| Pasta | Conteúdo |
|---|---|
| `data/` | Tabelas de zonas, inimigos, itens, raridades, afixos, poções, elementos, magias, aparências, chefes, Fendas e sons |
| `scenes/` | Cenas do Godot |
| `scripts/Core` | Orquestração, catálogo, viagem entre zonas, Fendas e autosave |
| `scripts/Rifts` | Regras, plano e corrida das Fendas |
| `scripts/World` | Geração de mapas, cidade, waypoint, portal e navegação |
| `scripts/Players` | Personagem, atributos, vida e mana, comandos e câmera |
| `scripts/Enemies` | Inimigos, horda, povoamento dos mapas e ações do chefe |
| `scripts/Skills` | Árvores, passivas, aprimoramentos, atalhos e estimativa de DPS |
| `scripts/Combat` | Projéteis, magias, dano e efeitos |
| `scripts/Items` | Geração de loot, poções e coleta |
| `scripts/Chat` | Limpeza do texto e limite de mensagens, usados pelo jogo e pelo servidor |
| `scripts/Online` | Sala, jogadores juntos na cidade e nos mapas, e troca de itens |
| `scripts/Persistence` | Contrato de save e implementação em JSON |
| `scripts/Accounts` | Login, pedidos ao servidor e aviso de conexão |
| `scripts/Actions` | Ações que mudam itens, ouro e XP, e o sorteio de loot. O offline roda aqui, e o online roda as mesmas classes no servidor |
| `scripts/Interface` | HUD, barra de ações e janelas |
| `scripts/Mobile` | Controles de toque e tudo que só existe no celular |
| `scripts/Audio` | Barramentos de volume, efeitos, música e ligação com os eventos do jogo |
| `tools/audio` | Gerador dos sons e das músicas |

## Chat

O chat começa no canto de baixo à esquerda (`ChatPanel`). **Enter** abre o campo, Enter de novo envia e fecha, e Esc ou um clique fora fecha sem enviar. Enquanto se escreve, o herói não anda nem ataca, mas o jogo não para. As mensagens somem depois de 10 segundos e voltam ao abrir o chat ou quando chega outra.

- **Abas:** **Local**, **Global** e **Trade**, lado a lado no topo. A aba aberta escolhe o que aparece e para onde a mensagem vai. Clique ou Tab troca de aba, e um ponto marca a aba com mensagem nova. Com o chat fechado aparecem as mensagens dos três canais.
- **Local** (azul): só quem está na mesma sala de amigos vê. Vai direto entre os jogadores (`RoomChatChannel`), com o nome do personagem, e funciona também no offline.
- **Global** (amarelo): todos que estão com um personagem aberto no modo online veem. Passa pelo servidor da conta (`GlobalChat` e `ChatHub`), com o nome da conta, conferido pelo servidor, para ninguém falar no nome de outro. Quem entra vê as últimas 50 mensagens ao abrir o chat.
- **Trade** (verde): anúncios de compra e venda para todos que estão online, pelo mesmo caminho do Global e com as próprias últimas 50 mensagens. Cada conta manda uma mensagem a cada 30 segundos (`ChatPace.TradeInterval`), regra conferida pelo servidor. Quem tenta antes vê quantos segundos faltam, e o texto escrito não se perde.
- **Mostrar um item:** Shift + clique em um item da mochila ou equipado põe o nome dele na mensagem, um item por mensagem. Com o chat aberto, quem passa o mouse no nome vê a descrição completa, comparada com o que está usando. No Global e no Trade, o jogo manda só o identificador, e o servidor busca o item no personagem salvo (`ChatItemFinder`), então ninguém mostra um item que não tem. No Local, o item vai direto entre os jogadores e só é conferido com as tabelas do jogo. Itens do baú não podem ser mostrados, porque o baú é privado. Se o servidor for de uma versão sem este recurso, aparece **[item indisponível]** e um aviso para quem enviou.
- **Item raro:** quando cai um item **Único**, **Heroico** ou **Profano** no modo online, todos veem no Global quem encontrou (nome do personagem e, entre parênteses, o da conta), com o item para passar o mouse. No Único aparece também o chefe. O anúncio sai do servidor, que é quem sorteia o item (`DropHerald`), então não dá para inventar. As raridades anunciadas são as que têm `isAnnouncedToEveryone` em `data/rarities.json`. Únicos trocados com a mercadora não são anunciados.
- **Lugar e tamanho:** com o chat aberto, arraste pela palavra **Chat**, no topo, à direita das abas, e puxe as bordas ou os cantos para mudar o tamanho (`PanelReshaper`). Dois cliques nela voltam ao padrão. Fica salvo em `user://settings.json` para todos os personagens, e em outra resolução o chat continua do mesmo lado (`ChatPlacement`). Fechado, ele não recebe o mouse, para não atrapalhar os ataques.
- **Limites:** 200 letras por mensagem e 5 mensagens a cada 6 segundos por pessoa no Local e no Global (`ChatPace`). O texto é limpo por `ChatText` e aparece sempre como texto puro, sem formatação.
- **Nada é gravado:** o servidor guarda as últimas mensagens só na memória, e elas se perdem quando ele reinicia. O jogo deixa um pedido aberto por até 7 segundos, respondido assim que alguém fala, então a mensagem chega na hora sem o jogo ficar perguntando.

## Rede do co-op

Os jogadores de uma sala conversam direto entre si, sem passar pelo servidor da conta. Cada mensagem fica num canal em `scripts/Online`:

- **Monstros:** quem comanda o mapa envia o estado deles 20 vezes por segundo (`HordeSnapshotChannel`), em pacotes de até 40. `HordeSnapshotFilter` escolhe, para cada amigo, só os que mudaram: perto dele, sempre; a mais de 1300 px, 1 em cada 4 envios. Cada monstro é reenviado inteiro 1 vez por segundo, para corrigir pacote perdido.
- **Golpes de quem visita:** todos os golpes do mesmo passo de física vão juntos (`AllyStrikeChannel`). Congelar, envenenar e puxar vão à parte.
- **Ficha do herói:** `CombatEchoChannel` envia só o que muda o golpe que o amigo vê (magias, atributos e equipamento), no máximo a cada meio segundo. XP, abates, moedas, missões e cargas de poção ficam de fora em `LoadoutSerializer`: um campo novo do save que mude durante a luta precisa entrar nessa lista, senão a ficha volta a ser enviada a cada monstro morto (`RoomTrafficTests` confere).

Numa luta com 120 monstros acordados, quem abre a sala enviava 340 a 350 KB/s para um amigo, com picos de 900 KB/s, e agora envia 62 KB/s, com picos de 73. Quem visita enviava 300 a 330 KB/s e agora envia menos de 30.

## Save

No modo online os saves ficam no servidor (veja [Backend](#backend-em-desenvolvimento)). No offline, no Windows: `%APPDATA%\Godot\app_userdata\ARPG Base\characters\`, um arquivo por personagem

## Cenário e animações

`data/sceneries.json` define árvores, arbustos, pedras, detalhes, casas e bancada de um lugar. Uma zona usa um cenário pelo campo `sceneryId`; sem ele, continua com as paredes em blocos. Os sprites do pacote ficam em escala 2x.

A fonte, a bancada da forja, o boneco de treino e o waypoint são arte própria do projeto, desenhada por `tools/art/illustrated/generate_town.py`. O waypoint tem duas versões, apagado e aceso (`waypoint_dormant.png` e `waypoint_active.png`); o feixe de luz é desenhado em `Waypoint`.

Um inimigo com o campo `animation` em `data/enemies.json` usa uma folha com uma linha para cada ação: parado, correndo, atacando e morrendo. `eliteTexturePath` troca o visual dos elites.

**Andar em 4 direções.** `runDown` e `runUp` em `animation` dão a corrida de frente e de costas; o monstro usa a de lado quando anda mais para os lados e a de frente ou de costas quando o movimento é bem mais vertical. Sem elas, ele continua correndo de lado. Todos os monstros animados e os elites têm frente e costas nas linhas 5 e 6 da folha, menos dois casos: os golems já são desenhados de frente, então `runDown` usa a própria corrida e só as costas (linha 5, sem os olhos) são novas; e o Caranguejo de Concha anda de lado como todo caranguejo, então não mudou. As linhas novas são geradas por `tools/art/generate_monster_directions.py` (Python 3 com Pillow): `python tools/art/generate_monster_directions.py`. Cada desenho de base (orc, esqueleto, espectro, lobo...) é feito uma vez com as cores da própria folha, e as variantes recoloridas e os elites recebem as mesmas linhas com as cores trocadas pela correspondência de pixels entre as duas folhas. As folhas originais, só com as 4 linhas de lado, ficam em `tools/art/directional_references/monsters`.

**Andar em 8 direções (heróis).** `body.png` tem 12 colunas e 10 linhas: parado e andando em cinco vistas (baixo, diagonal para baixo, lado, diagonal para cima e cima). As da esquerda são espelhadas, mas só o corpo: o herói é destro nas 8 direções, com a arma na mão direita e o escudo ou o arco na esquerda (`HeroView.IsMirrored` troca os ombros em `HeroRig.GetShoulders`). Por isso, virado para a esquerda, a arma fica no braço de trás e o escudo aparece na frente do corpo. Cabeça, tronco e pernas giram juntos. Andando, o herói olha para onde vai; atacando ou parado, para a mira. Se ele recua enquanto ataca, a passada roda ao contrário. O ritmo do passo acompanha a velocidade. A Clássica é uma imagem só e não muda.

**Movimento das magias.** O herói mexe o corpo e a arma em toda magia e no ataque básico: inclina, avança, agacha, gira, rola e ergue a arma. No Redemoinho de Machados ele gira de verdade, mostrando frente, lados e costas, e os machados e o vento acompanham o mesmo ângulo; no fim, termina a volta e para virado para a mira. Tudo fica em `data/hero_motions.json`:

- `skillMotions` diz qual movimento cada magia usa. `meleeAttack`, `bowAttack` e `magicAttack` são as sequências do ataque básico.
- Cada movimento em `motions` tem a duração (`seconds`) e as poses (`keys`), com `at` de 0 a 1. Os ângulos são em graus e se espelham quando o herói mira para a esquerda: `lean` inclina, `turn` gira o corpo em volta de si, `roll` dá cambalhota e `weaponAngle` gira a arma. `forward`, `lift` e `weaponReach` são pixels, `stretch` é a altura do corpo e `weaponRaise` ergue a arma (0 a 1). No arco, `draw` é o quanto a mão puxa (1 é a corda toda puxada e, acima disso, o braço fica no limite) e `hold` diz se ela segura a corda (1) ou já soltou (0).
- `turnsPerSecond` mantém o herói girando enquanto a magia durar. `leapShare` é a parte do movimento feita no ar, ajustada ao tempo do salto, e `leapHeight` multiplica a altura. `hasTrail` liga o rastro da arma corpo a corpo, `hasGlow` acende de leve a ponta da arma e `hasSigil` desenha um círculo mágico no chão durante a conjuração (`CastSigil`), os dois na cor do elemento da magia.
- Uma magia nova precisa de uma linha em `skillMotions`; os testes de `rules/ArpgBase.Rules.Tests` conferem isso.

Os movimentos são só visuais: não mudam dano, alcance, recarga nem velocidade. No co-op, os amigos veem os mesmos movimentos.

O giro usa `spin.png` na pasta de cada aparência, com 16 direções, indicado por `spinTexturePath` e `spinFrameCount` em `data/skins.json`. É gerado junto com `body.png` por `tools/art/characters/generate_characters.py`. Uma aparência sem essa folha só vira de lado durante o giro.

## Desempenho

Com muitos monstros e muitas magias em área (Fendas altas), o combate segue algumas regras para não derrubar o FPS:

- **Busca de alvos por região:** `EnemyGrid` guarda os monstros numa grade de 96 px, montada no máximo uma vez por passo de física, e `EnemyHorde.FindWithin` olha só as células que alcançam o raio, em vez de todos os monstros do mapa.
- **Alerta uma vez só:** o primeiro golpe num monstro acorda os vizinhos num raio de 260 px; os golpes seguintes não repetem a busca (`Enemy.HasAlertedAllies`).
- **Números de dano limitados:** no máximo 80 na tela (os mais antigos saem primeiro) e no máximo um por monstro a cada 0,12 s, menos os críticos, que sempre aparecem (`DamageNumberThrottle`). A largura de cada texto é calculada uma vez, ao criar.
- **Formas em malha:** as chamas e estacas das áreas no chão, os brilhos e as fitas dos efeitos e as peças do `WeaponPainter` viram triângulos uma vez só (`PolygonMeshCache` e `SoftMeshes`) e são reaproveitados a cada quadro, mudando só posição, escala e cor. Há no máximo 24 efeitos curtos de magia ao mesmo tempo (`CombatEffects.ShowSpell`).
- **Animação só na tela:** a `EnemyHorde` anima os monstros num laço só, e só os que estão na tela (com 160 px de folga). O quadro do sprite só é trocado quando muda. Num mapa com uns 600 monstros parados, o processamento caiu de 1,55 ms para 0,6 ms por quadro.

Num teste com 280 monstros e 30 áreas de veneno pulsando a cada 0,25 s, o processamento caiu de 69 ms para 7,4 ms por quadro, e cada golpe de 44 para 15 microssegundos.

Desenho e memória:

- **Sombras e barras dos monstros em lote:** a sombra e o anel de elite de todos os monstros na tela são desenhados juntos por `EnemyGroundMarks`, logo abaixo dos atores, e as barras de vida por `EnemyHealthBars`, logo acima deles e abaixo das magias e dos números de dano. Antes, cada monstro desenhava os dele no meio dos outros, e o Godot não conseguia juntar nada (2 a 3 chamadas de desenho por monstro). As formas (disco, anel e losango) são texturas geradas uma vez em `ShapeTextures`.
- **Barra de ações em camadas:** `ActionBarPainter` desenha todos os botões em fases (fundos e ícones, ícones das magias, recarga, bordas e textos) e só redesenha quando algum botão muda. Os ícones são carregados uma vez.
- **Minimapa:** os monstros, o herói e os marcos são desenhados com as texturas de `ShapeTextures`, que se juntam num lote só, em vez de um círculo ou polígono por ponto.
- **Cenário fora da tela:** `SceneryCuller` guarda o plano das árvores, pedras e do resto do cenário em blocos de 512 px e só cria os sprites de um bloco quando a câmera chega perto (320 px de folga). Depois de criados, os blocos longe ficam escondidos. Um mapa tem uns 11 mil enfeites, e criar todos na entrada travava a troca de mapa.
- **Menos lixo na memória:** as somas das passivas (`SkillBook`), o laço de física da horda, o dano periódico dos monstros, as transformações das magias e os cones do `CombatEffects` não usam mais LINQ nem criam listas e delegates a cada quadro. Isso evita as coletas grandes do .NET, que travavam o jogo por uns 150 ms.
- **Artes já carregadas:** `TextureCache` guarda as texturas de monstros e cenário do mapa atual e do anterior, para não ler do disco de novo a cada entrada.
- **Magias calculadas uma vez:** `CharacterSkills.CreateProfile` guarda o resultado até algo do personagem mudar. Atributos (`Character.Stats`) só são refeitos quando mudam nível, equipamento, pontos, magias ou efeitos de poção (`NotifyPowerChange`); XP, ouro, itens na mochila e cargas de poção usam `NotifyChange`, que só avisa.
- **Janelas no máximo uma vez por quadro:** `FrameRefresh` junta vários avisos de mudança do mesmo quadro numa atualização só. Use-o ao ligar uma janela a `Character.Changed`, `Quests.Changed` ou à carteira.
- **Monstros sem física em campo aberto:** longe de paredes, o monstro anda somando a velocidade; perto delas, usa `MoveAndSlide`. O resultado é o mesmo.
- **Caminhos em vetores:** `FlowField` usa vetores do tamanho do mapa em vez de dicionários. O traçado de cada semente continua idêntico, o que o co-op exige.

Num teste com 220 monstros e o herói lançando Bola de Fogo, Chuva de Meteoros e Sopro do Dragão sem parar, as chamadas de desenho por quadro caíram de cerca de 1.180 para cerca de 580, e a memória alocada pelo jogo, de 27,6 MB/s para 3,3 MB/s, sem nenhuma coleta grande em 10 segundos.

Na revisão seguinte, com 220 monstros acordados e cada classe lançando as magias sem parar, a memória alocada caiu de cerca de 150 KB para 46 KB por quadro, o pior quadro caiu de 58–83 ms para 17–49 ms, e a troca de mapa caiu pela metade.

## Créditos

Fonte dos títulos: Cinzel, sob a SIL Open Font License (`assets/fonts/Cinzel-LICENSE.txt`).
Fonte dos textos: Philosopher, sob a SIL Open Font License (`assets/fonts/Philosopher-LICENSE.txt`).

Orcs e esqueletos do ato 1: adaptados do Pixel Crawler - Free Pack, de Anokolisa (https://anokolisa.itch.io), com cores ajustadas para cada mapa. Termos em `assets/pixel_crawler/LICENSE.txt`. O cenário, as casas e o chão de todos os atos são arte própria do projeto (`tools/art/illustrated`); só as cores de cada bioma foram tiradas dos desenhos antigos do pacote, guardados em `color_references`. A pasta `assets/pixel_crawler` manteve o nome.

Bolsinho: arte própria do projeto, desenhada por código no jogo (`CompanionSprite`).

Ícones das magias e passivas novas (Guardião, Ceifador, Necromante, Arqueiro, Duelista e mestrias): arte própria do projeto, desenhada por código no estilo dos ícones antigos, um por magia, em `assets/skills/<id>.png`. Nenhum nó de árvore repete ícone.

Monstros dos atos 2 a 4: os esqueletos e orcs vêm do Pixel Crawler - Free Pack, recoloridos para cada ato (`assets/pixel_crawler/undead`): Afogado, Cuspidor do Lodo, Espectro Gélido, Espectro de Cinzas e Esqueleto em Brasa. Os caranguejos, lobos, cães e golems são arte própria do projeto, desenhada por código no estilo do pacote (`assets/pixel_crawler/beasts`). Os chefes dos atos 2 a 4 continuam com a arte antiga.

Arte do ato 5: os monstros e o mapa do mundo vêm de `tools/art/generate_umbral_act.py` (Python 3 com Pillow, rodando dentro de `tools/art`; aceita os nomes `monsters` ou `map`). A Sombra Rastejante e o Acólito do Vazio são adaptados do Pixel Crawler - Free Pack, de Anokolisa, em tons de roxo; o Cão da Noite e o Colosso Umbral partem das nossas feras. O Umbrael, a Lanterna Sombria e o continente novo do mapa são arte própria do projeto. Os arquivos ficam em `assets/pixel_crawler/umbral`.

Efeitos das magias: arte própria do projeto, gerada por código em `tools/art/spells` (simulação de fluido, ruído e traços), sem imagens de terceiros. Os arquivos ficam em `assets/effects/spells`.

Moldura da vida e da mana: arte própria do projeto, desenhada por código no jogo (`PlayerFrameArt`), inspirada só no estilo de ARPGs como Hero Siege.

Ícones dos itens: adaptados do 38 Free Fantasy Weapons & Armor Icons, de AssetSmithy (https://assetsmithy.itch.io), com anel, amuleto e os três cintos nossos. Termos em `assets/items/LICENSE.txt`. Os arquivos não podem ser redistribuídos soltos, então o repositório deve continuar privado.

Sons e músicas: áudio próprio do projeto, gerado por código em `tools/audio` (sem amostras de terceiros).
