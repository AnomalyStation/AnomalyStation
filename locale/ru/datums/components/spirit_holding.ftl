# machine draft
sleeps = { CAPITALIZE(CASE($a1, "nom")) } спит.{ $a2 }
# machine draft
use-in-your-hands-to-attempt-to = {" "}Используйте { CASE($a1, "acc") } в руках, чтобы попытаться его пробудить.
# machine draft
is-alive = { CAPITALIZE(CASE($a1, "nom")) } жив{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
already-channeling = уже направляете силу!
# machine draft
spirits-are-unwilling = духи не желают!
# machine draft
anomalous-otherworldly-energies-block-yo = Аномальные потусторонние энергии не дают вам разбудить { CASE($a1, "acc") }!
# machine draft
try-as-you-might-the-spirit-within = Как бы вы ни старались, дух внутри спит.
# machine draft
channeling = направление...
# BandaStation: code/modules/mob/mob_helpers.dm
do-you-want-to-play-as = Хотите ли вы играть за - { $a1 }?
# machine draft
spirit-of-s-blade = Дух клинка { CASE($a1, "gen") }
# machine draft
silence = тишина...
# machine draft
the-spirit-of = Дух { CASE($a1, "gen") }
# machine draft
what-are-you-named = Как вас зовут?
# machine draft
spectral-nomenclature = Спектральная номенклатура
# machine draft
you-begin-to-exorcise = Вы начинаете изгонять { CASE($a1, "acc") }...
# machine draft
you-were-exorcised = Вы были изгнаны!
# machine draft
exorcises = { CAPITALIZE(CASE($a1, "nom")) } изгоняет { CASE($a2, "acc") }!
# machine draft
you-successfully-exorcise = Вы успешно изгоняете { CASE($a1, "acc") }!
# machine draft
you-were-destroyed = Вы были уничтожены!
# machine draft
the-new-vessel-for-your-spirit-has = Новое вместилище вашего духа уничтожено! Вы остаётесь неприкаянным призраком.
# machine draft
your-blade-did-not-select-a-valid = Ваш клинок не выбрал подходящее имя! Подождите, пока он попробует снова.
# machine draft
possessed-blade = одержимый клинок
