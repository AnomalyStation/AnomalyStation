# machine draft
tries-to-speak-but-cant-theyre-choking = { CAPITALIZE(CASE($a1, "nom")) } пытается говорить, но не может! Они задыхаются!
# machine draft
you-try-to-breathe-but-theres-a = Вы пытаетесь дышать, но есть преграда! Вы задыхаетесь!
# machine draft
choking = { CAPITALIZE(WORD($a1)) } задыха{ GENDER($a1) ->
        [female] ется
        [neuter] ется
        [plural] ются
       *[male] ется
    }!
# machine draft
cant-get-it-down = не снять!
# machine draft
already-helping = уже помогаете!
# machine draft
already-helping-someone = уже помогает кому-то!
# BandaStation: modular_bandastation/translations/public/ru_emotes.toml
hand = рука
# machine draft
paw = лапа
# machine draft
wraps-arms-around-s-stomach-and-begins = { CAPITALIZE(CASE($a1, "nom")) } обхватывает руками живот { CASE($a3, "gen") } и начинает резко толкать кулаками к себе!
# machine draft
wraps-arms-around-you-and-begins-thrusti = { CAPITALIZE(CASE($a1, "nom")) } обхватывает вас руками и начинает толкать руками вам в грудь. { $a3 }, как больно!
# machine draft
places-s-on-s-back-and-begins = { CAPITALIZE(CASE($a1, "nom")) } кладёт обе руки на спину { CASE($a4, "gen") } и начинает яростно по ней бить!
# machine draft
you-feel-s-s-on-your-back = Вы чувствуете на своей спине { $a2 ->
         [paw] лапы
        *[hand] руки
    } { CASE($a1, "gen") }, а затем повторяющиеся удары!
# machine draft
vomits-up-gonna-make-it = { CAPITALIZE(CASE($a1, "nom")) } извергает { CASE($a2, "acc") }. { CAPITALIZE(WORD($a3)) } { GENDER($a3) ->
        [female] справится
        [neuter] справится
        [plural] справятся
       *[male] справится
    }!
# machine draft
you-vomit-up-that-accursed-blockage-you = Вы выблёвываете этот проклятый засор. ВЫ МОЖЕТЕ ДЫШАТЬ! Сломанная грудь - адская цена за это.
# machine draft
need-2-free-hands = нужно 2 свободные руки!
# machine draft
too-late = слишком поздно...
# machine draft
must-be-able-to-move-them = нужна возможность двигать их!
# machine draft
must-be-facing-them = нужно смотреть на них!
# machine draft
must-be-facing-the-same-way = должны быть повёрнуты в одну сторону!
