# machine draft
parries-with = { CAPITALIZE(CASE($a1, "nom")) } парирует { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }!
# machine draft
is-trying-to-impale-self-with-it = { CAPITALIZE(CASE($a1, "nom")) } пытается насадить { GENDER($a2) ->
       *[male] себя
        [female] себя
        [neuter] себя
        [plural] себя
    } на { CASE($a3, "acc") }! Это могло бы быть попыткой самоубийства, не будь оно таким СВЯТЫМ.
# machine draft
you-try-to-impale-yourself-with-but = Вы пытаетесь насадить себя на { CASE($a1, "acc") }, но это СЛИШКОМ СВЯТО...
# machine draft
takes-the-place-of-your-arm = { CAPITALIZE(CASE($a1, "nom")) } занимает место вашей руки!
# machine draft
as-you-lay-your-hands-on-it = Когда вы кладёте руки на { CASE($a1, "acc") }, { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } цепляется за вашу руку!
# machine draft
your-pride-reflects-on-victim = Ваша гордость отражается на %VICTIM.
# machine draft
you-feel-insecure-taking-on-attackers-bu = Вы чувствуете неуверенность, принимая на себя бремя %ATTACKER.
# machine draft
sneak-attack-avoided = скрытая атака предотвращена!
# machine draft
sneak-attack = внезапная атака!
# machine draft
is-killing-self-with-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } убивает себя { CASE($a3, "ins") }! Похоже на попытку приблизиться к богу!
# machine draft
is-killing-self-with-it-looks-like-2 = { CAPITALIZE(CASE($a1, "nom")) } убивает себя { CASE($a3, "ins") }! Похоже на попытку отдалиться от бога!
# machine draft
you-are-blessed-by-carp-sie-wild = Вас благословил Карп-Си. Дикие космические карпы больше не будут на вас нападать.
