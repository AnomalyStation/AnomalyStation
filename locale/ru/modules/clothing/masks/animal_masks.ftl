# machine draft
its-voicebox-is-currently-alt-click-to = Его голосовой модуль сейчас { $a1 ->
        [disabled] выключен
       *[enabled] включён
    }. <b>Alt-клик</b>, чтобы переключить.
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
disabled = выключено
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
enabled = включено
# machine draft
you-s-voicebox = Вы { $a1 ->
        [disabled] выключаете
       *[enabled] включаете
    } голосовой модуль { CASE($a2, "gen") }.
# machine draft
face = лицо { CASE($a1, "gen") }
# machine draft
it-looks-like-a-mask-but-closer = Похоже на маску { CASE($a1, "gen") }, но при ближайшем осмотре видно, что она сплавлена с лицом этого человека!
# machine draft
was-cursed = { CAPITALIZE(CASE($a1, "nom")) } проклят{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
s-curse-has-been-lifted = Проклятие { CASE($a1, "gen") } снято!
