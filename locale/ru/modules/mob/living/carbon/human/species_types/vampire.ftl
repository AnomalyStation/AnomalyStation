# machine draft
you-ran-out-of-blood = У вас кончилась кровь!
# machine draft
you-dont-belong-here = Вам здесь не место!
# machine draft
vampires-are-afflicted-with-the-thirst-n = Вампиры поражены Жаждой и вынуждены утолять её, выпивая кровь другого живого существа. Однако им не нужно дышать или есть обычную пищу. Они мгновенно обратятся в прах, если у них закончится кровь или они войдут в священную зону. Зато гробы стабилизируют и лечат их, а ещё они могут превращаться в летучих мышей!
# machine draft
a-classy-vampire-they-descend-upon-space = Элегантный вампир! Они спускаются на Space Station 13 каждый год, чтобы пугать экипаж! "Блиг!!"
# machine draft
vampires-are-unholy-beings-blessed-and-c = Вампиры - нечестивые существа, благословлённые и проклятые Жаждой. Жажда требует от них питаться кровью, чтобы оставаться живыми, и взамен даёт много бонусов. Из-за этого вампиры разделились на два клана: одни принимают силы как благословение, другие отвергают.
# machine draft
coffin-brooding = Высиживание в гробу
# machine draft
vampires-can-delay-the-thirst-and-heal = Вампиры могут отсрочить Жажду и лечиться, отдыхая в гробу. Так вот почему они так делают!
# machine draft
vampire-clans = Кланы вампиров
# machine draft
vampires-belong-to-one-of-two-clans = Вампиры принадлежат к одному из двух кланов - Привитым и Изгоям. Изгои не следуют многим вампирским традициям, а Привитые получают уникальные имена и колорит.
# machine draft
against-god-and-nature = Против Бога и природы
# machine draft
almost-all-higher-powers-are-disgusted-b = Почти все высшие силы испытывают отвращение к существованию вампиров, и вход в часовню - по сути самоубийство. Не делайте этого!
# machine draft
the-thirst = Жажда
# machine draft
in-place-of-eating-vampires-suffer-from = Вместо еды вампиры страдают от Жажды. Жажды чего? Крови! Клыки позволяют им хватать людей и пить их кровь, и они умрут, если она закончится. Заметьте, неважно, чью кровь вы пьёте: при употреблении она вся превращается в вашу группу крови.
# machine draft
minor-undead = Малая нежить
# machine draft
are-minor-undead-minor-undead-enjoy-some = { CAPITALIZE(CASE($a1, "nom")) } - малая нежить. Малая нежить пользуется некоторыми преимуществами мёртвых, например, не нуждается в дыхании и еде, но не получает многих иммунитетов к среде, которые есть у полной нежити.
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# machine draft
stabs-with-sharp-teeth-and-drains-its = { CAPITALIZE(CASE($a1, "nom")) } вонзает { $a3 } острые зубы в { CASE($a2, "acc") } и высасывает содержимое!
# machine draft
you-stab-with-your-sharp-teeth-and = Вы вонзаете острые зубы в { CASE($a1, "acc") } и высасываете содержимое!
# machine draft
you-hear-a-stabbing-sound-followed-by = Вы слышите звук удара ножом! ... А затем хлюпанье?
# BandaStation: code/modules/reagents/reagent_containers/cups/_cup.dm
you-swallow-a-gulp-of = Вы делаете глоток из { CASE($a1, "gen") }.
# machine draft
you-just-drained-blood-wait-a-few = Вы только что слили кровь, подождите несколько секунд!
# machine draft
youre-already-full = Вы уже сыты!
# machine draft
you-need-a-living-victim = Вам нужна живая жертва!
# machine draft
doesnt-have = У { CASE($a1, "gen") } нет { CASE($a2, "gen") }!
# machine draft
doesnt-have-anything-inside-of-them-you = Внутри { CASE($a1, "gen") } нет ничего, что вы могли бы переварить!
# machine draft
tries-to-bite-you-but-stops-before = { CAPITALIZE(CASE($a1, "nom")) } пытается вас укусить, но останавливается, не коснувшись!
# machine draft
is-blessed-you-stop-just-in-time = { CAPITALIZE(CASE($a1, "nom")) } благословлён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }! Вы вовремя останавливаетесь, чтобы не загореться.
# machine draft
tries-to-bite-you-but-recoils-in = { CAPITALIZE(CASE($a1, "nom")) } пытается укусить вас, но с отвращением отшатывается!
# machine draft
is-draining-your-blood = { CAPITALIZE(CASE($a1, "nom")) } высасывает вашу кровь!
# machine draft
you-drain-some-blood = Вы выкачиваете немного крови!
# machine draft
you-finish-off-s-supply = Вы добиваете запас { CASE($a2, "gen") } { CASE($a1, "gen") }.
# machine draft
reeks-of-garlic-you-cant-bring-yourself = От { CASE($a1, "gen") } разит чесноком! Вы не можете заставить себя пить такую порченую кровь.
