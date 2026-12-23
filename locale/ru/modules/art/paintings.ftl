# machine draft
puts-on = { CAPITALIZE(CASE($a1, "nom")) } кладёт { CASE($a2, "acc") } на { CASE($a3, "acc") }.
# machine draft
you-place-on = Вы кладёте { CASE($a1, "acc") } на { CASE($a2, "acc") }.
# machine draft
you-dont-even-have-a-id-and = У вас даже нет ID, а вы хотите быть покровителем искусств?
# machine draft
no-valid-non-departmental-account-found = Подходящий недепартаментный счёт не найден.
# machine draft
you-cant-afford-this = Вы не можете себе этого позволить.
# machine draft
how-much-do-you-want-to-offer = Сколько вы хотите предложить?
# machine draft
patronage-amount = Сумма покровительства
# machine draft
painting-patron-of = Картина: покровитель { CASE($a1, "gen") }
# machine draft
transaction-failure-please-try-again = Сбой транзакции. Попробуйте ещё раз.
# machine draft
painting-patronage-cut = Картина: сокращение покровительства
# machine draft
cut-on-patronage-received-account-now-ho = Доля с полученного покровительства вычтена, на счёте теперь { $a1 } { $a2 }.
# machine draft
nanotrasen-trust-foundation-thanks-you-f = Фонд доверия Нанотрейзен благодарит вас за вклад. Теперь вы официальный покровитель этой картины.
# machine draft
do-you-want-to-change-the-frame = Хотите изменить вид рамки сейчас? Вы сможете сделать это позже в эту смену Alt-кликом, пока вы покровитель.
# machine draft
patronage-frame = Рама покровителя
# BandaStation: code/game/objects/items/cards_ids.dm
yes = Да
# BandaStation: code/game/objects/items/cards_ids.dm
no = Нет
# machine draft
any-painting-placed-here-will-be-archive = Любая картина, помещённая здесь, будет архивирована в конце смены.
# machine draft
use-wirecutters-to-remove-the-painting = Используйте кусачки, чтобы снять картину.
# machine draft
you-remove-the-painting-from-the-frame = Вы вынимаете картину из рамы.
# machine draft
wont-fit-in-this-frame = { CAPITALIZE(CASE($a1, "nom")) } не поместится в эту раму.
# machine draft
you-frame = Вы обрамляете { CASE($a1, "acc") }.
# machine draft
you-need-a-reachable-wall-to-the = Вам нужна доступная стена { $a1 ->
         [right] справа
        *[left] слева
    } от этой, чтобы повесить эту раму!
# machine draft
theres-already-an-item-on-the-wall = На стене { $a1 ->
         [right] справа
        *[left] слева
    } от этой уже есть предмет!
# machine draft
alt-click-to-change-select-a-new = <b>Alt-клик</b>, чтобы выбрать новый вид рамы этой картины.
# machine draft
painting = картина - { $a1 }
    .gen = картины - { $a1 }
    .dat = картине - { $a1 }
    .acc = картину - { $a1 }
    .ins = картиной - { $a1 }
    .pre = картине - { $a1 }
    .gender = female
# machine draft
too-far-away = слишком далеко!
# machine draft
frame-set-to = рама изменена
# machine draft
the-painting-hasnt-been-archived-yet-and = Картина ещё не заархивирована и пропадёт в конце смены, если не поместить её в подходящую раму. Продолжить?
# machine draft
unarchived-painting = Незаархивированная картина
# machine draft
what-do-you-want-to-name-the = Как вы хотите назвать картину?
# machine draft
title-your-masterpiece = Назовите свой шедевр
# machine draft
do-you-want-to-sign-it-or = Хотите подписать картину или остаться анонимом?
# machine draft
sign-painting = Подписать картину?
