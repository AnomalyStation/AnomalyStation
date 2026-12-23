# machine draft
you = Вы { $a1 ->
        [slurp] прихлёбываете
        [sip] потягиваете
        [guzzle] хлещете
        [drink] пьёте
        [quaff] залпом пьёте
        [suck] сосёте
        [bite] кусаете
        [chew] жуёте
        [nibble] обгладываете
        [gnaw] грызёте
        [gobble] уплетаете
       *[chomp] хрумкаете
    } { CASE($a2, "acc") }{ $a3 }.
# machine draft
restoring-some-health = , восстанавливая немного здоровья
# machine draft
hurting-yourself-in-the-process = , причиняя себе вред
# machine draft
you-2 = Вы { $a1 ->
        [slurp] прихлёбываете
        [sip] потягиваете
        [guzzle] хлещете
        [drink] пьёте
        [quaff] залпом пьёте
        [suck] сосёте
        [bite] кусаете
        [chew] жуёте
        [nibble] обгладываете
        [gnaw] грызёте
        [gobble] уплетаете
       *[chomp] хрумкаете
    } { CASE($a2, "acc") }.
# machine draft
s = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [slurp] прихлёбывает
        [sip] потягивает
        [guzzle] хлещет
        [drink] пьёт
        [quaff] залпом пьёт
        [suck] сосёт
        [bite] кусает
        [chew] жуёт
        [nibble] обгладывает
        [gnaw] грызёт
        [gobble] уплетает
       *[chomp] хрумкает
    } { CASE($a3, "acc") }.
# machine draft
s-2 = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [slurp] прихлёбывает
        [sip] потягивает
        [guzzle] хлещет
        [drink] пьёт
        [quaff] залпом пьёт
        [suck] сосёт
        [bite] кусает
        [chew] жуёт
        [nibble] обгладывает
        [gnaw] грызёт
        [gobble] уплетает
       *[chomp] хрумкает
    } { CASE($a3, "acc") }{ $a4 }
# machine draft
and-seems-to-hurt = , и, похоже, вредит себе!
