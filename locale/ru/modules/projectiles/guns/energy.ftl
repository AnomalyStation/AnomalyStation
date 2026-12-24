# BandaStation: code/modules/projectiles/guns/energy.dm
error-unable-to-interface-with = ОШИБКА: невозможно взаимодействие с { CASE($a1, "ins") }.
# machine draft
standard-models-of-this-projectile-weapo = У стандартных моделей этого метательного оружия { $a1 }.
# machine draft
a-theoretically-infinite-number-of-shots = теоретически бесконечное число выстрелов в режиме { CASE($a1, "gen") } из-за эзотерического или несуществующего наступательного потенциала.
# machine draft
on-mode-before-collapsing-from = { CAPITALIZE($a1) } в режиме «{ $a2 }», прежде чем цель рухнет от { $a3 }.
# machine draft
on-mode-before-collapsing-from-immense-p = { CAPITALIZE($a1) } на режиме { $a2 }, прежде чем рухнуть от нестерпимой боли.
# BandaStation: code/modules/projectiles/guns/energy.dm
a-theoretically-infinite-number-of-shots-2 = теоретически бесконечное количество выстрелов на режиме - { $a1 }.
# machine draft
set-to = установлено на { CASE($a1, "acc") }
# BandaStation: code/modules/projectiles/guns/ballistic.dm
is-putting-the-barrel-of-in-mouth = { CAPITALIZE(CASE($a1, "nom")) } вставляет ствол { CASE($a2, "gen") } себе в рот. Кажется, { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пытается совершить самоубийство!
# BandaStation: code/modules/projectiles/guns/energy.dm
melts-face-off-with = { CAPITALIZE(CASE($a1, "nom")) } расплавляет себе лицо с помощью { CASE($a3, "gen") }!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
panics-and-starts-choking-to-death = { CAPITALIZE(CASE($a1, "nom")) } паникует и начинает задыхаться до смерти!
# BandaStation: code/modules/projectiles/guns/energy.dm
is-pretending-to-melt-face-off-with = { CAPITALIZE(CASE($a1, "nom")) } притворяется, что расплавляет себе лицо с помощью { CASE($a3, "gen") }! Кажется, { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пытается совершить самоубийство!</b>
# machine draft
tries-to-light-with-but-it-doesnt = { CAPITALIZE(CASE($a1, "nom")) } пытается поджечь { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }, но ничего не выходит. Придурок.
# machine draft
casually-lights-with-damn = { CAPITALIZE(CASE($a1, "nom")) } небрежно поджигает { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }. Чёрт.
# machine draft
tries-to-light-with-but-only-succeeds = { CAPITALIZE(CASE($a1, "nom")) } пытается зажечь { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }, но лишь полностью это уничтожает. Вот болван.
# machine draft
mode = { $a1 } { $a1 ->
        [one] режим
        [few] режима
       *[many] режимов
    }
# machine draft
shot = { $a1 } { $a1 ->
        [one] выстрел
        [few] выстрела
       *[many] выстрелов
    }
# machine draft
immense-pain = невыносимой боли
# machine draft
their-wounds = полученных ран
# machine draft
text = { CASE($a1, "nom") }
