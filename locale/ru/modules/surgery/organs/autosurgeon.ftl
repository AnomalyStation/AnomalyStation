# BandaStation: code/modules/surgery/organs/autosurgeon.dm
already-has-an-implant-stored = { CAPITALIZE(CASE($a1, "nom")) } уже содержит имплант.
# BandaStation: code/modules/surgery/organs/autosurgeon.dm
is-used-up-and-cannot-be-loaded = { CAPITALIZE(CASE($a1, "nom")) } достигает предела использования и не может загружать новые импланты.
# machine draft
is-not-compatible-with = { CAPITALIZE(CASE($a1, "nom")) } несовместим{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } с { CASE($a2, "ins") }.
# BandaStation: code/modules/research/rdconsole.dm
is-stuck-to-your-hand = { CAPITALIZE($a1) } застрял в вашей руке!
# BandaStation: code/modules/surgery/organs/autosurgeon.dm
currently-has-no-implant-stored = { CAPITALIZE(CASE($a1, "nom")) } в данный момент не хранит имплантов.
# BandaStation: code/modules/surgery/organs/autosurgeon.dm
has-already-been-used-the-tools-are = { CAPITALIZE(CASE($a1, "nom")) } не имеет больше зарядов. Устройства сложены и не могут быть реактивированны.
# BandaStation: code/modules/surgery/organs/autosurgeon.dm
prepares-to-use-on = { CAPITALIZE(CASE($a1, "nom")) } собирается использовать { CASE($a2, "acc") } на { CASE($a3, "pre") }.
# BandaStation: code/modules/surgery/organs/autosurgeon.dm
you-prepare-to-use-on = Вы собираетесь использовать { CASE($a1, "acc") } на { CASE($a2, "pre") }.
# BandaStation: code/modules/surgery/organs/autosurgeon.dm
presses-a-button-on-as-it-plunges = { CAPITALIZE(CASE($a1, "nom")) } нажимает на кнопку на { CASE($a2, "pre") }, и тот врезается в тело { CASE($a3, "gen") }.
# BandaStation: code/modules/surgery/organs/autosurgeon.dm
you-press-a-button-on-as-it = Вы нажимаете на кнопку на { CASE($a1, "pre") }, и тот врезается в тело { CASE($a2, "gen") }.
# machine draft
presses-a-button-on-as-it-plunges-2 = { CAPITALIZE(CASE($a1, "nom")) } нажимает на кнопку на { CASE($a2, "pre") }, и тот вонзается в тело { CASE($a1, "gen") }.
# BandaStation: code/modules/surgery/organs/autosurgeon.dm
you-press-a-button-on-as-it-2 = Вы нажимаете на кнопку на { CASE($a1, "pre") }, и тот врезается в ваше тело.
# machine draft
insertion-failed = вставка не удалась!
# BandaStation: code/modules/surgery/organs/autosurgeon.dm
theres-no-implant-in-for-you-to = Внутри { CASE($a1, "gen") } нет имплантов!
# BandaStation: code/modules/surgery/organs/autosurgeon.dm
you-remove-the-from = Вы убираете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
text = { $a1 } ({ $a2 })
    .gen = { CASE($a1, "gen") } ({ $a2 })
    .dat = { CASE($a1, "dat") } ({ $a2 })
    .acc = { CASE($a1, "acc") } ({ $a2 })
    .ins = { CASE($a1, "ins") } ({ $a2 })
    .pre = { CASE($a1, "pre") } ({ $a2 })
    .gender = { GENDER($a1) }
# machine draft
looks-like-its-been-used-up = { CAPITALIZE($a1) } Похоже, он уже израсходован.
