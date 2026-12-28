---
name: arte-de-personagem
description: Como desenhar e animar os heróis deste jogo (aparências, 5 vistas que viram 8 direções, passada, braços, arma e escudo presos à mão). Use ao criar ou mudar uma aparência, a caminhada, a pose da arma ou do escudo, ou ao desenhar uma arma nova que aparece na mão do herói.
---

# Arte e movimento dos personagens

O herói é montado em camadas: o **corpo** (folha de quadros sem braços), os **braços** (peças que o jogo dobra) e a **arma e o escudo**, que ficam sempre no ponto onde a mão está. Nada é colado à mão no PNG: tudo sai dos geradores em `tools/art/characters`. Mude o gerador e gere de novo.

## Regras que não mudam

1. **O corpo inteiro gira junto.** Cabeça, tronco, cinto, capa, pernas e pés usam o mesmo ângulo (`Turn`). Nunca troque só a cabeça nem espelhe só uma parte.
2. **A arma nasce na mão.** O punho fica sobre o cabo, e o cabo passa pelo ponto de pegada. Nunca desenhe punho na textura da arma nem posicione a arma a uma distância fixa do corpo.
3. **O herói é destro nas 8 direções.** A arma fica sempre na mão direita dele, e o escudo ou o arco na esquerda. Virado para a direita, a mão direita é a de perto; virado para a esquerda, é a de longe, e o escudo passa para a frente do corpo. O corpo é espelhado, as mãos não: `HeroView.IsMirrored` troca os ombros. Dando a volta inteira, a arma só muda de lado da tela duas vezes, ao passar pelo perfil. O escudo só aparece se o personagem tiver um equipado. Nunca desenhe escudo no corpo.
4. **O que está longe fica atrás.** Nas diagonais, o ombro, a orelha e o chifre do lado de lá passam por trás do corpo ou da cabeça; os do lado de cá, pela frente. O lado de perto é o ângulo -90 (`facing(-90) > 0`). Enfeite da testa some atrás do elmo quando o herói está de costas, e só a ponta aparece.
5. **No golpe, o punho gira mais que o braço.** A mão faz um arco curto na frente do corpo, o cotovelo aponta para baixo e a arma completa o giro. Em arma pesada as duas mãos ficam no cabo. De costas, a arma passa por trás do corpo quando o golpe vai para o fundo.
6. **Cada arma tem o seu gesto.** Cajado e varinha ficam sempre erguidos e se inclinam para o alvo, nunca apontam para o chão. No arco, a mão mais distante segura e a mais próxima puxa a corda até o rosto, com a flecha encaixada, e solta. O cotovelo que puxa vai para trás, na linha do ombro ou abaixo dela, nunca para cima, e o corpo fica parado: nada de balançar o tronco no tiro. A corda em repouso fica perto do arco, senão não sobra espaço para puxar. A corda nunca vai desenhada na textura. O arco fica perpendicular à flecha. De frente e de costas ele é uma linha vertical, com textura própria. Na diagonal a flecha desce ou sobe perto de 30 graus, não 45: mais que isso deita o arco na barriga. Cada vista tem a sua pose fixa em `bowStances`, e a mira só inclina um pouco essa pose. De costas, o arco aparece ao lado do corpo e o cotovelo que puxa abre para fora.
7. **A passada precisa parecer passo:** um pé apoiado no chão indo para trás enquanto o outro sobe e avança, joelho dobrando, corpo mais alto quando as pernas se cruzam, braço oposto à perna.
8. **O rosto continua visível.** Em repouso, arma e escudo não cobrem os olhos em nenhuma vista.
9. **Conforto visual:** sem giros rápidos fora das magias, sem clarões, sem tremor. O balanço da cabeça fica em poucos pontos.
10. **Só arte original** ou com licença adequada, creditada no README. Outros jogos servem de inspiração, nunca de cópia.
11. Código sem comentários e com nomes em inglês. Textos do jogo em português.

## As vistas

| Linha | Ângulo (`yaw`) | Direção na tela |
| --- | --- | --- |
| 0 | 0 | baixo, de frente |
| 1 | 45 | diagonal para baixo e direita |
| 2 | 90 | direita, perfil |
| 3 | 135 | diagonal para cima e direita |
| 4 | 180 | cima, de costas |

As três direções da esquerda são o corpo das linhas 1, 2 e 3 espelhado, com a arma na outra mão do desenho (regra 3). A prévia em Python mostra só as cinco vistas da tabela: confira as da esquerda no jogo. `body.png` tem 12 colunas e 10 linhas de 256 px: as 5 vistas paradas (8 quadros) e as 5 andando (12 quadros). O centro do corpo é x = 128 e o chão é y = 250.

## Arquivos

| Arquivo | Para quê |
| --- | --- |
| `skins.py` | Cores, roupa e proporções de cada aparência |
| `turn.py` | Onde fica um ponto do corpo em cada ângulo (`at`, `span`, `facing`) |
| `heads.py`, `themed_heads.py` | Cabeça, cabelo, barba, elmo, chapéu e capuz |
| `ornaments.py` | Mantos, emblemas e texturas de roupa |
| `body.py` | Tronco, pernas, botas, capa, aljava e a posição dos ombros |
| `gait.py` | Respiração e passada |
| `arms.py` | Peças do braço: dois braços, antebraço e punho |
| `puppet.py` | Imita em Python o que o jogo faz com braços, arma e escudo |
| `generate_characters.py` | Grava `body`, `spin`, `arms`, `portrait` e `data/skin_rigs.json` |
| `preview.py` | Folha de conferência, folha do golpe (uma linha por vista) e GIF andando |

No jogo: `HeroFacing` escolhe a direção, `HeroHold` a pose da mão, `HeroGrip` encaixa a arma, `HeroArmBend` dobra o cotovelo e `HeroArms` junta tudo. A pose de repouso existe em `HeroHold.Rest` e em `Puppet._find_rest`; se mudar uma, mude a outra. O mesmo vale para o golpe: `HeroHold.Aim` e `HeroArms.PlaceLayers` no jogo, `Puppet._find_aimed` e a ordem das camadas em `Puppet.compose` na prévia.

## Pegada das armas

`data/weapon_grips.json` tem duas listas:

- `holds`: a pose de cada tipo de arma. `handForward` e `handDown` são a mão em relação ao ombro, `angle` é a inclinação da arma (negativo aponta para cima) e `isTwoHanded` põe a outra mão no cabo.
- `grips`: uma linha por textura. `x` e `y` são o ponto do cabo que vai na mão, contados do canto superior esquerdo da imagem; `artAngle` é para onde a arma aponta no desenho (-45 na diagonal, 0 nos arcos); `supportDistance` é onde vai a segunda mão ao longo do cabo; `tipDistance` é a distância até a ponta, usada no rastro e no brilho.

Arma nova: desenhe só a arma, sem mão, ache o ponto do cabo e acrescente a linha. Um teste falha se faltar.

## Como trabalhar

1. Veja o estado atual antes de mudar: `python tools/art/characters/preview.py viking_raider build/previa axe_iron`.
2. Mude o gerador, não o PNG.
3. Gere a prévia de novo e **abra a imagem**. Olhe as cinco vistas, paradas e andando, com cada tipo de arma da classe.
4. Gere as folhas: `python tools/art/characters/generate_characters.py` (todas) ou com o id da aparência.
5. Compile e rode `dotnet test rules/ArpgBase.Rules.Tests`.
6. Confira no jogo andando nas 8 direções, atacando e parado.

Os geradores precisam de Python 3 com Pillow. Textura nova precisa do `.import` com `mipmaps/generate=true`.

## Aparência nova

1. Acrescente a `Skin` em `skins.py`, com um `outfit` existente ou um novo em `heads.py` e `body.py`.
2. Gere as folhas e acrescente a entrada em `data/skins.json`, com `bodyTexturePath`, `spinTexturePath`, `portraitTexturePath` e `armsTexturePath`.
3. Atualize a seção "Aparências" do README.

## Lista de conferência

- [ ] Nas cinco vistas dá para dizer para onde o herói olha só pela silhueta.
- [ ] A cabeça e os pés apontam para o mesmo lado.
- [ ] Punho fechado sobre o cabo em todos os quadros, sem vão entre braço e ombro.
- [ ] Dando a volta nas 8 direções, a arma continua na mão direita do herói, e o escudo ou o arco na esquerda.
- [ ] Nas armas de duas mãos, as duas mãos ficam no cabo.
- [ ] Nas diagonais aparece só um ombro inteiro na frente do peito.
- [ ] Nenhuma orelha, chifre ou enfeite nasce no meio da testa ou da nuca.
- [ ] Machado e marreta parados apontam para cima nas cinco vistas.
- [ ] Na folha do golpe, a arma não atravessa a cabeça nas vistas de costas e o braço não gira como uma vareta.
- [ ] No tiro, dá para ver a corda esticar, a flecha encaixada e a mão soltar. Ao conjurar, o cajado não toca o chão nem tapa o rosto.
- [ ] De lado, o tronco também está de perfil (peito para a frente, costas curvas, fivela e abertura da roupa só na borda). Virar só a cabeça não vale.
- [ ] De costas, a arma e o escudo passam por trás do corpo.
- [ ] O último quadro da passada emenda no primeiro.
- [ ] O pé apoiado não sobe nem flutua.
- [ ] Nada cortado na borda do quadro de 256 px.
- [ ] Lido no tamanho do jogo, e não só ampliado.
