# machine draft
the-feedback-blows-s-arm-off = Обратная связь отрывает руку { CASE($a1, "dat") }!
# machine draft
the-feedback-releases-a-bright-flash-of = Обратная связь выпускает яркую вспышку света!
# machine draft
the-spell-bounces-from-s-skin-back = Заклинание отскакивает от кожи { CASE($a1, "gen") } обратно в вашу руку!
# machine draft
s-explodes-off-of-them-into-a = { CAPITALIZE(CASE($a2, "nom")) } { CASE($a1, "gen") } отрывается и разлетается лужей кровавых ошмётков!
# machine draft
spreads-arms-apart-lightning-arcing-betw = { CAPITALIZE(CASE($a1, "nom")) } разводит руки, и между ними пробегают молнии! Похоже, { GENDER($a1) ->
        [female] она
        [neuter] оно
        [plural] они
       *[male] он
    } уход{ GENDER($a1) ->
        [female] ит
        [neuter] ит
        [plural] ят
       *[male] ит
    } с шумом!
# BandaStation: code/modules/spells/spell_types/touch/smite.dm
shia-kazing = ШИЯ КАЗИНГ!!
