# machine draft
come-from-a-brain-trauma-so-they = { CAPITALIZE(CASE($a1, "nom")) } происходит от травмы мозга, так что должен быть хотя бы углеродным!
# machine draft
come-from-a-brain-trauma-so-they-2 = { CAPITALIZE(CASE($a1, "nom")) } происходит от травмы мозга, так что для этого НУЖЕН МОЗГ.
# machine draft
someone-became-obsessed = Кто-то стал одержимым!<br>
# machine draft
the-spent-a-total-of-being-near = { CAPITALIZE(CASE($a1, "nom")) } провёл{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } в общей сложности { $a2 } рядом с { CASE($a3, "ins") }!
# machine draft
the-had-no-trauma-attached-to-their = У { CASE($a1, "gen") } не было травмы, связанной с антагонистическими привычками! Либо это баг, либо администратор ошибочно выдал антага этому доброму самаритянину, и всё сломалось! Можете уже показаться!!
# BandaStation: code/modules/antagonists/_common/antag_datum.dm
the-was-successful = <span class='greentext big'>{ $a1 } был успешен!</span>
# BandaStation: code/modules/antagonists/_common/antag_datum.dm
the-has-failed = <span class='redtext big'>{ $a1 } провалился!</span>
# machine draft
murder-the = Убейте { CASE($a1, "acc") }, { CASE($a2, "acc") }.
# machine draft
free-objective = Свободная цель
# BandaStation: code/modules/antagonists/obsessed/obsessed.dm
murder-s-coworker = Убейте { $a1 }, коллегу { $a2 }.
# BandaStation: code/modules/antagonists/obsessed/obsessed.dm
spend-around-while-theyre-alive = Проведите { $a1 } возле { $a2 }, пока они живы.
# BandaStation: code/modules/antagonists/obsessed/obsessed.dm
hug-times-while-theyre-alive = Обнимите { $a1 } { $a2 } раз, пока они живы.
# BandaStation: code/modules/antagonists/obsessed/obsessed.dm
take-a-photo-of-while-theyre-alive = Сделайте фото { $a1 }, пока они живы, и храните фотографию у себя.
# machine draft
steal-s-family-heirloom-they-cherish = Украдите семейную реликвию { CASE($a1, "gen") }, { $a2 }, которую они берегут.
# machine draft
the-did-not-go-near-their-obsession = { CAPITALIZE($a1) }: за весь раунд объект одержимости так и остался без единого визита! Это чрезвычайно впечатляет!
