# machine draft
is-not-moving = { CAPITALIZE(CASE($a1, "nom")) } не двигается.
# machine draft
seems-to-be-active = { CAPITALIZE(CASE($a1, "nom")) }, похоже, активен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
it-looks-like-the-proboscis-has-been = Похоже, хоботок был удалён.
# machine draft
leaps-at-s-face = { CAPITALIZE(CASE($a1, "nom")) } прыгает в лицо { CASE($a2, "dat") }!
# machine draft
leaps-at-your-face = { CAPITALIZE(CASE($a1, "nom")) } прыгает вам в лицо!
# machine draft
smashes-against-s = { CAPITALIZE(CASE($a1, "nom")) } бьётся о { CASE($a3, "acc") } { CASE($a2, "gen") }!
# machine draft
smashes-against-your = { CAPITALIZE(CASE($a1, "nom")) } бьётся о ваш { CASE($a2, "acc") }!
# machine draft
tears-off-of-s-face = { CAPITALIZE(CASE($a1, "nom")) } срывает { CASE($a2, "acc") } с лица { CASE($a3, "gen") }!
# machine draft
tears-off-of-your-face = { CAPITALIZE(CASE($a1, "nom")) } срывает { CASE($a2, "acc") } с вашего лица!
# machine draft
falls-limp-after-violating-s-face = { CAPITALIZE(CASE($a1, "nom")) } обмякает, осквернив лицо { CASE($a2, "gen") }!
# machine draft
falls-limp-after-violating-your-face = { CAPITALIZE(CASE($a1, "nom")) } обмякает, осквернив ваше лицо!
# machine draft
violates-s-face = { CAPITALIZE(CASE($a1, "nom")) } насилует лицо { CASE($a2, "gen") }!
# machine draft
violates-your-face = { CAPITALIZE(CASE($a1, "nom")) } насилует ваше лицо!
# machine draft
curls-up-into-a-ball = { CAPITALIZE(CASE($a1, "nom")) } сворачивается в клубок!
# machine draft
is-latched-on-too-tight-get-help = { CAPITALIZE(CASE($a1, "nom")) } слишком плотно присосал{ GENDER($a1) ->
       *[male] ся
        [female] ась
        [neuter] ось
        [plural] ись
    }! Позовите на помощь или дождитесь, пока отпустит!
# machine draft
theres-something-moving-inside-of = Внутри { CASE($a1, "gen") } что-то шевелится!
# machine draft
aaaa = АААА!!
