# Itens, atributos e builds

Referência para criar e equilibrar itens. Os números valem o que está em `data/affixes.json`, `data/items.json`, `data/builds.json`, `data/rarities.json` e `data/difficulties.json`; ao mudar as tabelas, atualize este arquivo.

## Builds e itens de build

| Build | Especialização | Bônus de foco | Peças | Chefes que soltam |
|---|---|---|---|---|
| **Fogo** (da Pira) | Elementalista | Dano de Fogo, nível nas magias de Fogo, Dano de habilidade, Velocidade de conjuração, Inteligência, Mana por segundo, Chance crítica | Cajado de Brasa, Varinha de Brasa, Diadema de Seda, Anel de Safira, Anel de Osso, Amuleto Lunar, Amuleto de Âmbar | Ignaroth, Kael'thar |
| **Gelo** (da Geada) | Elementalista | Dano de Gelo, nível nas magias de Gelo, Dano de habilidade, Velocidade de conjuração, Inteligência, Mana por segundo, Redução de recarga | Cajado de Gelo, Varinha de Gelo, Diadema de Seda, Anel de Safira, Anel de Osso, Amuleto Lunar, Amuleto de Âmbar | Eiravel, Kael'thar |
| **Raio** (da Tormenta) | Elementalista | Dano de Raio, nível nas magias de Raio, Dano de habilidade, Velocidade de conjuração, Inteligência, Mana por segundo, Chance crítica, Dano crítico | Cajado de Trovão, Varinha de Trovão, Diadema de Seda, Anel de Safira, Anel de Osso, Amuleto Lunar, Amuleto de Âmbar | Morvanna, Vexara |
| **Ceifador** (da Ceifa) | Ceifador | Dano de Morte, nível nas magias de Morte, Dano de habilidade, Velocidade de conjuração, Inteligência, Mana por segundo, Dano crítico, Vida por abate | Cajado de Ossos, Varinha de Ossos, Diadema de Seda, Túnica Rúnica, Anel de Safira, Anel de Osso, Amuleto Lunar, Amuleto de Âmbar | Vulkhar, Umbrael, Gorrak |
| **Necromante** (da Cripta) | Necromante | Dano de Veneno, nível nas magias de Veneno, Dano de habilidade, Velocidade de conjuração, Inteligência, Mana por segundo, Mana máxima | Cajado de Peçonha, Varinha de Peçonha, Diadema de Seda, Anel de Safira, Anel de Osso, Amuleto Lunar, Amuleto de Âmbar | Vulkhar, Morvhal |
| **Viking** (do Saqueador) | Viking | Dano Físico, nível nas magias Físicas, Velocidade de ataque, Dano crítico, Força, Vida por abate, Dano de habilidade | Machado de Guerra, Martelo Rúnico, Machado de Ferro, Elmo de Ferro, Couraça Remendada, Anel de Rubi, Anel de Osso, Amuleto de Âmbar | Ignaroth, Vulkhar, Morvhal |
| **Guardião** (da Muralha) | Guardião | Armadura, Chance de bloqueio, Vida máxima, Vitalidade, Força, Vida por segundo, Dano Físico, nível nas magias Físicas | Espada do Norte, Machado de Ferro, Escudo Longo, Escudo de Carvalho, Elmo Fechado, Armadura de Placas, Anel de Rubi, Amuleto do Lobo | Morvanna, Umbrael, Gorrak |
| **Duelista** (do Duelo) | Duelista | Chance crítica, Dano crítico, Velocidade de ataque, Destreza, Dano Físico, nível nas magias Físicas | Rapieira, Sabre, Elmo de Ferro, Anel de Osso, Amuleto de Âmbar | Eiravel, Vexara, Kael'thar |
| **Saraivada** (da Saraivada) | Saraivada | Projéteis, Velocidade de ataque, Dano Físico, nível nas magias Físicas, Mana por segundo, Mana máxima, Destreza | Arco Curto, Arco de Caça, Elmo de Ferro, Couraça Remendada, Anel de Safira, Amuleto Lunar | Ignaroth, Umbrael, Gorrak |
| **Peçonha** (da Víbora) | Peçonha | Dano de Veneno, nível nas magias de Veneno, Velocidade de ataque, Dano de habilidade, Destreza, Mana por segundo | Arco Peçonhento, Elmo de Ferro, Anel de Osso, Amuleto de Âmbar | Morvanna, Morvhal |
| **Atirador de Elite** (do Atirador) | Atirador de Elite | Chance crítica, Dano crítico, Dano, Ignora resistência, Dano Físico, nível nas magias Físicas, Destreza | Arco Longo, Arco de Caça, Elmo de Ferro, Anel de Osso, Amuleto de Âmbar | Eiravel, Vexara, Kael'thar |

Nyxhar, o chefe final das Fendas, solta itens de todas as builds.

## Atributos do personagem

| Atributo | O que cada ponto dá | Principal de |
|---|---|---|
| Força | +0,6% Dano crítico, +1,2 Armadura | Viking, Guardião |
| Destreza | +0,12% Chance crítica | Duelista, Saraivada, Peçonha, Atirador de Elite |
| Inteligência | +0,25% Dano de habilidade | Elementalista, Ceifador, Necromante |
| Energia | +3 Mana máxima, +0,1 Mana por segundo | — |
| Vitalidade | +5 Vida máxima, +0,06 Vida por segundo | — |

O atributo principal também aumenta o dano total da especialização.

## Bônus que os itens sorteiam

"—" vale para todos, e peças sem classe sorteiam qualquer bônus da lista. Porcentagens: a primeira faixa é no nível 1 e a segunda a partir do nível 60. Valores fixos: faixa de nível 1, que cresce 12% por nível e com a raridade.

| Bônus | Faixa | Onde sai | Nível mínimo | Raridade mínima | Só para peças de |
|---|---|---|---|---|---|
| Dano | 2–4 | arma, anel | 1 | — | — |
| Velocidade de ataque | 2,4–5,6% → 6–14% | arma, anel | 1 | — | Viking e Guardião, Duelista, Arqueiro |
| Velocidade de conjuração | 2,4–5,6% → 6–14% | arma, anel | 1 | — | Mago |
| Chance crítica | 1,2–2,8% → 3–7% | arma, anel, amuleto | 1 | — | — |
| Vida máxima | 8–18 | armadura, anel, elmo, calça, escudo, amuleto, cinto | 1 | — | — |
| Velocidade de movimento | 3–8% | armadura, anel | 1 | — | — |
| Vida por abate | 1–2 | arma, armadura, anel | 1 | — | — |
| Velocidade de ataque | 1,2–2,8% → 3–7% | armadura, botas | 1 | — | — |
| Velocidade de conjuração | 1,2–2,8% → 3–7% | armadura, botas | 1 | — | — |
| Dano | 1–2 | armadura, elmo, amuleto | 1 | — | — |
| Projéteis | 1 | arma | 20 | — | Mago, Arqueiro |
| Mana máxima | 5–10 | arma, elmo, armadura, calça, anel, cinto | 1 | — | — |
| Mana por segundo | 0,4–1 | arma, anel, elmo, amuleto, cinto | 1 | — | — |
| Armadura | 3–6 | escudo, elmo, armadura, calça, botas, cinto | 1 | — | — |
| Chance de bloqueio | 0,8–1,6% → 2–4% | escudo | 1 | — | — |
| Dano de Fogo | 2–4,8% → 5–12% | arma, amuleto, elmo, escudo | 1 | — | Mago |
| Dano de Gelo | 2–4,8% → 5–12% | arma, amuleto, elmo, escudo | 1 | — | Mago |
| Dano de Raio | 2–4,8% → 5–12% | arma, amuleto, elmo, escudo | 1 | — | Mago |
| Dano de Morte | 2–4,8% → 5–12% | arma, amuleto, elmo, escudo | 1 | — | Mago |
| Dano de Veneno | 2–4,8% → 5–12% | arma, amuleto, elmo, escudo | 1 | — | Mago, Arqueiro |
| Força | 2–4 | escudo, armadura, calça, anel | 1 | — | — |
| Destreza | 2–4 | botas, calça, anel, arma | 1 | — | — |
| Inteligência | 2–4 | arma, elmo, amuleto, anel | 1 | — | Mago |
| Energia | 2–4 | elmo, amuleto, arma, botas, cinto | 1 | — | — |
| Vitalidade | 2–4 | armadura, calça, escudo, botas, elmo, cinto | 1 | — | — |
| Dano de habilidade | 2–4,8% → 5–12% | arma, amuleto, elmo | 1 | — | — |
| Dano crítico | 3,2–8% → 8–20% | arma, anel, amuleto | 1 | — | — |
| Vida por segundo | 0,6–1,4 | armadura, anel, escudo, amuleto, cinto | 1 | — | — |
| Dano Físico | 2–4,8% → 5–12% | arma, amuleto, elmo, escudo | 1 | — | Viking e Guardião, Duelista, Arqueiro |
| Cura das poções de vida | 10–25% | cinto | 1 | — | — |
| Mana das poções de mana | 10–25% | cinto | 1 | — | — |
| Poções de vida carregadas | 2 | cinto | 1 | — | — |
| Poções de mana carregadas | 2 | cinto | 1 | — | — |
| Redução de recarga | 1,2–3,2% → 3–8% | elmo, amuleto, anel, arma | 10 | Raro | — |
| nível em todas as magias | 1 | amuleto, elmo, arma | 30 | Lendário | — |
| nível nas magias de Fogo | 1–2 | arma, amuleto, elmo | 15 | Raro | Mago |
| nível nas magias de Gelo | 1–2 | arma, amuleto, elmo | 15 | Raro | Mago |
| nível nas magias de Raio | 1–2 | arma, amuleto, elmo | 15 | Raro | Mago |
| nível nas magias Físicas | 1–2 | arma, amuleto, elmo | 15 | Raro | Viking e Guardião, Duelista, Arqueiro |
| Ignora resistência | 2–4,8% → 5–12% | arma, amuleto | 20 | Raro | — |
| nível nas magias de Morte | 1–2 | arma, amuleto, elmo | 15 | Raro | Mago |
| nível nas magias de Veneno | 1–2 | arma, amuleto, elmo | 15 | Raro | Mago, Arqueiro |
| Destreza | 2–4 | arma, elmo, amuleto, anel | 1 | — | Arqueiro |

## Progressão no Normal

| Fase | Níveis | Vida dos monstros comuns | Dano dos monstros comuns | Peso do Lendário |
|---|---|---|---|---|
| Ato 1 | 1 a 9 | ×1 | ×1 | 0% até o nível 6, 9% no nível 9 |
| Ato 2 | 10 a 19 | ×1,25 | ×1,12 | 38% no nível 19 |
| Ato 3 | 20 a 29 | ×1,4 | ×1,18 | 68% no nível 29 |
| Ato 4 | 30 a 40 | ×1,6 | ×1,25 | 100% no nível 40 |
| Ato 5 | 40 a 50 | ×2 | ×1,32 | 100% |

O Profano começa a cair acima do nível 30 e chega ao peso cheio no nível 70. Os chefes não usam esses degraus: a vida deles já cresce de ato em ato.

## Progressão no Pesadelo e no Inferno

O herói chega de uma dificuldade com nível e itens acima dos primeiros mapas da seguinte. Os degraus abaixo multiplicam os números da dificuldade nos monstros comuns:

| Dificuldade | Ato | Níveis | Vida | Dano |
|---|---|---|---|---|
| Pesadelo | 1 | 31 a 40 | ×1,4 | ×1,18 |
| Pesadelo | 2 | 41 a 50 | ×1,25 | ×1,12 |
| Pesadelo | 3 | 51 a 60 | ×1,12 | ×1,06 |
| Pesadelo | 4 | 61 a 70 | ×1 | ×1 |
| Pesadelo | 5 | 71 a 80 | ×1,1 | ×1 |
| Inferno | 1 | 61 a 70 | ×1,2 | ×1,12 |
| Inferno | 2 | 71 a 80 | ×1,18 | ×1,08 |
| Inferno | 3 a 5 | 81 a 100 | ×1 | ×1 |

O nível dos monstros para em 100. No Inferno, o ato 5 inteiro é nível 100, e a dificuldade maior vem dos números base dos monstros dele.

## Criar uma build nova

1. Acrescente a build em `builds` de `data/builds.json`: `id`, `name`, `suffix` (vai depois do nome da peça), `classId`, `element`, `description`, `focusStats` e `baseItemIds`.
2. Dê a cada peça pelo menos 2 bônus de foco que saiam no espaço dela.
3. Coloque o `id` em `buildIds` de pelo menos um chefe.
4. Não mude o `id` de uma build que já foi lançada: ele faz parte do id do item nos saves.
