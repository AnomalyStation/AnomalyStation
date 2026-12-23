# machine draft
the-label-says-it-contains-ingredients = На этикетке указано, что внутри ингредиентов: { $a1 }.
# machine draft
its-sealed-with-a-bright-orange-rubber = Он запечатан ярко-оранжевой резиновой крышкой{ $a1 }.
# machine draft
with-an-assembly-attached-ontop-of-it = с прикреплённой сверху сборкой
# machine draft
it-can-be-sealed-with-a-lid = Его можно закрыть крышкой: <b>Альт-клик</b>.
# BandaStation: code/datums/components/food/edible.dm
what-the-hell-was-that-thing = Что это, черт побери, было?!
# BandaStation: code/datums/components/food/edible.dm
that-didnt-taste-very-good = Эта пища была ужасна...
# machine draft
i-love-this-taste = Обожаю этот вкус!
# machine draft
attempts-to-feed-something-from = { CAPITALIZE(CASE($a1, "nom")) } пытается накормить { CASE($a2, "acc") } чем-то из { CASE($a3, "gen") }.
# machine draft
attempts-to-feed-you-something-from = { CAPITALIZE(CASE($a1, "nom")) } пытается накормить вас чем-то из { CASE($a2, "gen") }.
# machine draft
feeds-something-from = { CAPITALIZE(CASE($a1, "nom")) } кормит { CASE($a2, "acc") } чем-то из { CASE($a3, "gen") }.
# machine draft
feeds-you-something-from = { CAPITALIZE(CASE($a1, "nom")) } кормит вас чем-то из { CASE($a2, "gen") }.
# machine draft
you-feel-someone-feed-you-something = Вы чувствуете, как кто-то вас чем-то кормит.
# machine draft
attempts-to-drink-from = { CAPITALIZE(CASE($a1, "nom")) } пытается пить из { CASE($a2, "gen") }.
# machine draft
you-attempt-to-drink-from = Вы пытаетесь пить из { CASE($a1, "gen") }.
# machine draft
drinks-from = { CAPITALIZE(CASE($a1, "nom")) } пьёт из { CASE($a2, "gen") }.
# BandaStation: code/modules/reagents/reagent_containers/cups/_cup.dm
you-swallow-a-gulp-of = Вы делаете глоток из { CASE($a1, "gen") }.
# machine draft
not-enough-to-pour = недостаточно для наливания
# machine draft
pouring = переливание...
# machine draft
starts-pouring-concrete-onto = { CAPITALIZE(CASE($a1, "nom")) } начинает заливать бетон на { CASE($a2, "acc") }.
# machine draft
you-start-pouring-concrete-onto = Вы начинаете заливать бетон на { CASE($a1, "acc") }...
# machine draft
interrupted = прервано
# machine draft
s-lid-already-has-an-assembly-attached = К крышке { CASE($a1, "gen") } уже прикреплена сборка!
# machine draft
already-has-attached-to-it = К { CASE($a1, "dat") } уже прикреплено: { $a2 }!
# machine draft
doesnt-have-an-igniter-to-connect-to = У { CASE($a1, "gen") } нет воспламенителя, к которому можно подключить { CASE($a2, "acc") }!
# BandaStation: code/modules/research/rdconsole.dm
is-stuck-to-your-hand = { CAPITALIZE($a1) } застрял в вашей руке!
# machine draft
you-attach-underneath-s-lid = Вы прикрепляете { CASE($a1, "acc") } под крышку { CASE($a2, "gen") }.
# machine draft
is-already-wired-to = { CAPITALIZE(CASE($a1, "nom")) } уже подключён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к { CASE($a2, "dat") }!
# machine draft
you-need-at-least-5-cable-pieces = Для подключения { CASE($a1, "gen") } нужно не менее 5 кусков кабеля!
# machine draft
you-wire-to = Вы подключаете { CASE($a1, "acc") } к { CASE($a2, "dat") }.
# BandaStation: code/modules/antagonists/heretic/items/eldritch_flask.dm
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон.
# machine draft
you-break-in = Вы ломаете { CASE($a1, "acc") } в { CASE($a2, "pre") }.
# machine draft
cut-the-wiring-first = сначала перережьте проводку!
# machine draft
cell-detached = батарея отсоединена
# machine draft
assembly-detached = узел отсоединён
# machine draft
lid = крышка { $a1 ->
        [sealed] закрыта
       *[unsealed] открыта
    }
# machine draft
sealed = запечатано
# machine draft
unsealed = распечатано
# machine draft
wiring-cut = проводка перерезана
# machine draft
you-attach-to-s-lid = Вы прикрепляете { CASE($a1, "acc") } к крышке { CASE($a2, "gen") }.
# machine draft
there-is-nothing-to-grind = Нечего измельчать!
# machine draft
you-are-too-tired-to-work = Вы слишком устали для работы!
# machine draft
you-start-grinding = Вы начинаете перемалывать...
# machine draft
you-try-to-grind-the-mortar-itself = Вы пытаетесь растереть саму ступку вместо { CASE($a1, "gen") }. Не удалось.
# machine draft
there-is-something-inside-already = Внутри уже что-то есть!
# machine draft
you-try-to-grind-but-it-fades = Вы пытаетесь измельчить { CASE($a1, "acc") }, но { GENDER($a1) ->
       *[male] он исчезает
        [female] она исчезает
        [neuter] оно исчезает
        [plural] они исчезают
    }!
# machine draft
attempts-to-grind-as-many-pieces-of = { CAPITALIZE(CASE($a1, "nom")) } пытается перемолоть как можно больше кусков { CASE($a2, "gen") }.
# machine draft
you-fail-to-grind = Вам не удаётся перемолоть { CASE($a1, "acc") }.
# machine draft
you-grind-into-a-nice-powder = Вы измельчаете { CASE($a1, "acc") } в мелкий порошок.
# machine draft
you-try-to-juice-but-it-fades = Вы пытаетесь выжать сок из { CASE($a1, "gen") }, но { GENDER($a1) ->
       *[male] он исчезает
        [female] она исчезает
        [neuter] оно исчезает
        [plural] они исчезают
    }!
# machine draft
you-fail-to-juice = Вам не удаётся выжать сок из { CASE($a1, "gen") }.
# machine draft
you-juice-into-a-fine-liquid = Вы выжимаете { CASE($a1, "acc") } в тонкую жидкость.
# machine draft
s-lid-is-too-small-to-fit = Крышка { CASE($a1, "gen") } слишком мала для { CASE($a2, "gen") }!
# machine draft
empty = пусто!
# machine draft
doused = смочено: { $a1 }
# machine draft
ejected = извлечено
# machine draft
cut-wires = Перерезать провода
# machine draft
toggle-lid = Открыть или закрыть крышку
# machine draft
detach-assembly = Отсоединить сборку
# machine draft
attach-assembly = Присоединить сборку
# machine draft
attach-cell = Подключить батарею
# machine draft
you-add-to = Вы добавляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
s-contents-spill-all-over-you = Содержимое { CASE($a1, "gen") } выплёскивается на вас!
