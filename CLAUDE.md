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
- Nomes descritivos em inglês. Textos do jogo em português.
- Early return, métodos curtos e uma responsabilidade por classe.
- Indentação de 4 espaços em C# e 2 em JSON.
- Números de balanceamento, itens, magias, inimigos e zonas ficam nas tabelas de `data/` sempre que possível.
- O dano real e o DPS mostrado usam a mesma conta, em `DamageFormula`. Não crie outra.

## Regras do jogo

- Conforto visual: câmera fixa no jogador, sem tremor e sem seguir o mouse. Evite giros rápidos e clarões fortes.
- Arte original ou de pacotes com licença que permita usar e alterar. Guarde os termos junto dos arquivos, registre o autor no `README.md` e inclua só o que for usado. Outros jogos servem só de inspiração.
- Saves ficam fora do projeto, em `%APPDATA%\Godot\app_userdata\ARPG Base`. Nunca apague nem edite. Mudanças no formato precisam continuar abrindo os saves antigos.
- O baú da conta é privado: nunca envie o conteúdo dele pela rede.
- Se mudar as mensagens de rede em `scripts/Online`, aumente `ProtocolVersion` em `GameRoom`.
- Plano do co-op: quem abre a sala controla monstros, dano e drops. Cada jogador salva o próprio personagem no próprio computador.

## Antes do push

1. `dotnet build ArpgBase.sln` com 0 erros e 0 avisos.
2. Importação sem erros, com o executável do Godot .NET: `godot --headless --path . --import`.
3. Teste do que mudou. Diga com clareza o que não foi possível testar.
4. Revise o `git diff` e atualize o `README.md` se o comportamento mudou.

## Sessões na nuvem

Nas sessões do Claude Code na nuvem (claude.ai/code, app do celular ou `claude --cloud`), o trabalho roda em Ubuntu e ninguém está olhando a conversa.

- O hook `SessionStart` roda `.claude/cloud-setup.sh`, que instala o .NET SDK 10 e o Godot 4.7.2 .NET quando faltam. No Windows ele não faz nada. Se `dotnet` ou `godot` faltar, rode `bash .claude/cloud-setup.sh` de novo.
- Não pare para perguntar. Decida pelo que a issue e este arquivo pedem, e escreva as dúvidas e decisões na descrição do Pull Request. Se a tarefa depender de uma resposta que só a pessoa pode dar, faça a parte que não depende e explique o resto.
- Siga o mesmo fluxo: branch a partir da `origin/main`, teste, commit, push e Pull Request. Se não conseguir abrir o Pull Request, deixe a branch enviada e diga no fim que ele pode ser criado pelo botão "Create PR".
- Jogar, ver a interface e o co-op não dá para testar na nuvem. Liste no Pull Request o que precisa ser testado no jogo.
- Nos comandos para testar, deixe `CAMINHO_DO_PROJETO` no lugar do caminho, porque a nuvem não sabe a pasta de cada pessoa.
- A nuvem não tem saves nem o baú de ninguém. Não crie saves de teste dentro do projeto.
