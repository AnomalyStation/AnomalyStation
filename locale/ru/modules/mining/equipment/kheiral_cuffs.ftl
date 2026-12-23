# machine draft
the-cuffs-gps-signal-is-on = GPS-сигнал наручников включён.
# machine draft
locks-around-their-neck-wrinkles-forming = { CAPITALIZE(CASE($a1, "nom")) } застёгивает { CASE($a2, "acc") } на шее, по лицу идут морщины. Похоже, { GENDER($a3) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a3) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
# machine draft
you-age-years = Вы стареете на { $a1 } { $a1 ->
        [one] год
       *[few] года
        [many] лет
    }!
# machine draft
at-the-ripe-age-of-your-cells = В зрелом возрасте { $a1 } { $a1 ->
        [one] года
       *[few] лет
        [many] лет
    } ваши клетки не справляются с циклом митоза, позволяя пескам времени захлестнуть вас.
# machine draft
gps-activated = GPS включён
# machine draft
gps-de-activated = GPS выключен
