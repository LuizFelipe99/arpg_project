# Instruções para o Claude

ARPG 2D em Godot 4.7.2 (.NET) com C# e .NET SDK 10, câmera de cima, WASD e mira no mouse. Dois desenvolvedores trabalham nele, cada um com o seu Claude. O Claude cria a branch, programa, testa e faz o push. As pessoas baixam a branch, testam no próprio computador e decidem o merge.

Responda em português do Brasil. O `README.md` descreve os sistemas do jogo e as pastas.

## Fluxo de cada tarefa

1. Rode `git status`. Se houver alteração que você não fez, pergunte antes de trocar de branch ou descartar.
2. Rode `git fetch --prune` e veja as branches e os Pull Requests abertos. Se outra pessoa já estiver mexendo nos mesmos arquivos, avise antes de começar.
3. Crie a branch a partir da `main` atualizada: `git switch -c feature/nome-curto origin/main --no-track`. Para correção, use `fix/nome-curto`.
4. Faça uma tarefa por branch. Se o pedido for grande, divida em partes que funcionem sozinhas.
5. Teste (veja "Antes do push"), faça o commit em português e o push com `git push -u origin HEAD`.
6. Abra um Pull Request para a `main` com o que mudou e o que testar no jogo. Sem acesso para abrir, passe o link que o GitHub mostra no push.
7. Entregue os comandos para testar, prontos para colar no PowerShell e com o caminho real da pasta da pessoa:

```powershell
cd CAMINHO_DO_PROJETO
git fetch
git switch nome-da-branch
git pull
dotnet build ArpgBase.sln
```

Se a pessoa pedir ajuste, continue na mesma branch.

## Issues

As tarefas ficam nas issues do GitHub. Quando a pessoa disser "faça a issue #12":

1. Leia a issue inteira e confira se as tarefas em "Depende de" já foram fechadas. Se não foram, avise antes de começar.
2. Veja em **Assignees** se ela está com outra pessoa. Se estiver, não comece. Se estiver livre, coloque a pessoa que pediu ou peça para ela se colocar.
3. Cada pessoa fica com uma issue por vez.
4. Use "Pronto quando" como lista do que entregar e testar.
5. Escreva `Closes #12` na descrição do Pull Request, para a issue fechar no merge. Se o Pull Request entregar só uma parte, escreva `Parte de #12`.
6. Se achar um problema fora da tarefa, sugira uma issue nova em vez de corrigir na mesma branch.

Ajustes pequenos pedidos na conversa não precisam de issue.

## Permissões

- Pode, sem perguntar: criar branch, commit, push na branch da tarefa e abrir Pull Request.
- Só quando a pessoa pedir: criar, editar ou fechar issues.
- Só quando a pessoa pedir, depois de testar: merge na `main`, com "Squash and merge", e apagar a branch.
- Nunca: push direto na `main`, `push --force` ou mexer na branch do outro sem combinar.

## Conflitos

- Antes do merge, traga a `main` para a branch com `git merge origin/main`, resolva e teste de novo.
- Mantenha o trabalho dos dois lados. Se as mudanças forem contraditórias, pergunte.
- `scenes/Hud.tscn`, `scenes/Main.tscn` e `project.godot` são os que mais conflitam. Altere só o necessário neles.
- O editor do Godot pode trocar espaços por tabs ao salvar. Não faça commit de arquivo em que só a indentação mudou.
- Inclua no commit os arquivos `.uid` e `.import`. Não inclua `.godot`, `bin` ou `obj`.

## Código

- Sem comentários no código.
- Nomes descritivos em inglês. Textos do jogo em português, sempre com `Localize(...)`, e com a tradução em `data/translations_en.json`. Veja "Idiomas" no `README.md` e confira com `python tools/localization/check_translations.py`.
- Early return, métodos curtos e uma responsabilidade por classe.
- Indentação de 4 espaços em C# e 2 em JSON.
- Números de balanceamento, itens, magias, inimigos e zonas ficam nas tabelas de `data/` sempre que possível.
- O que é só do celular fica em `scripts/Mobile`. Fora dela, só atrás de `MobilePlatform.IsActive`. O PC não pode mudar por causa do celular.
- O dano real e o DPS mostrado usam a mesma conta, em `DamageFormula`. Não crie outra.

## Regras do jogo

- Conforto visual: câmera fixa no jogador, sem tremor e sem seguir o mouse. Evite giros rápidos e clarões fortes.
- Arte original ou de pacotes com licença que permita usar e alterar. Guarde os termos junto dos arquivos, registre o autor no `README.md` e inclua só o que for usado. Outros jogos servem só de inspiração.
- Saves ficam fora do projeto, em `%APPDATA%\Godot\app_userdata\ARPG Base`. Nunca apague nem edite. Mudanças no formato precisam continuar abrindo os saves antigos.
- O baú da conta é privado: nunca envie o conteúdo dele a outros jogadores. No modo online, só o servidor da conta recebe.
- Item, ouro, essência, gema, Marca ou XP novos só nascem em uma ação de `scripts/Actions`. No online ela roda no servidor, que recusa o save com qualquer coisa criada fora dela.
- Se mudar as mensagens de rede em `scripts/Online`, aumente `ProtocolVersion` em `GameRoom`.
- Plano do co-op: quem abre a sala controla monstros, dano e drops. Cada jogador salva o próprio personagem no próprio computador.

## PC e celular

O jogo sai para PC e Android a partir da mesma `main`. Toda tarefa que o jogador vê ou usa precisa funcionar nos dois, na mesma branch, mesmo que a pessoa não peça o celular. Uma tarefa só está pronta quando:

- **Tem caminho pelo toque.** O que usa tecla, botão direito, Shift, Ctrl, roda do mouse ou passar o mouse por cima precisa de um equivalente: botão em `TouchControls`, atalho no **Menu**, segundo toque ou segurar o dedo.
- **Cabe na tela do celular.** Botões em tamanho bom para o dedo, sem ficar embaixo do analógico, dos botões de ataque ou do recorte da câmera.
- **Não mostra tecla no celular.** Textos com tecla passam por `MobilePlatform.HideKeys` ou têm uma versão para o toque.
- **É leve.** Efeitos novos precisam rodar bem no celular.
- **Foi testada nos dois modos:** o normal e `godot --path . -- --celular`, em 1280x720 e 1600x720.

Regras, dano, itens e saves são os mesmos nos dois. Código do jogo precisa compilar em .NET 9, usado no Android, e em .NET 10, usado no PC. Se algo não fizer sentido no celular, diga isso no Pull Request e explique o motivo. Na descrição, escreva o que testar no PC e o que testar no celular.

Os controles estão em "Celular" e a geração do APK em "Gerar o APK para Android", no `README.md`.

## Antes do push

1. `dotnet build ArpgBase.sln` com 0 erros e 0 avisos.
2. Importação sem erros, com o executável do Godot .NET: `godot --headless --path . --import`.
3. Teste do que mudou, no PC e no modo celular (`-- --celular`). Diga com clareza o que não foi possível testar.
4. Revise o `git diff` e atualize o `README.md` se o comportamento mudou.
