# machine draft
s-head-begins-to-collapse-in-on = Голова { CASE($a1, "gen") } начинает схлопываться внутрь!
# machine draft
you-hear-something-crack-and-explode-in = Вы слышите, как что-то трескается и взрывается кровавыми ошмётками.
# machine draft
as-consumes-it-begins-to-collapse-in = Пока { CAPITALIZE(CASE($a1, "nom")) } поглощает { CASE($a2, "acc") }, { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } начинает схлопываться!
# machine draft
you-hear-aggressive-crackling = Вы слышите агрессивный треск!
# machine draft
s-skin-bursts-into-flame = Кожа { CASE($a1, "gen") } вспыхивает пламенем!
# machine draft
you-feel-an-inner-fire-as-your = Вы чувствуете внутренний огонь, пока ваша кожа вспыхивает пламенем!
# machine draft
you-look-directly-into-good-thing-your = Вы смотрите прямо на { CASE($a1, "acc") }, хорошо, что ваше зрение защищено!
# machine draft
stares-blankly-at = { CAPITALIZE(CASE($a1, "nom")) } пустым взглядом смотрит на { CASE($a2, "acc") }!
# machine draft
you-look-directly-into-and-feel-weak = Вы смотрите прямо в { CASE($a1, "acc") } и чувствуете слабость.
# machine draft
your-head-feels-like-its-collapsing-in = Кажется, что ваша голова схлопывается внутрь себя! Это была очень плохая идея!
# machine draft
unstable = { GENDER($a1) ->
        [female] нестабильная
        [neuter] нестабильное
        [plural] нестабильные
       *[male] нестабильный
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] нестабильной
        [neuter] нестабильного
        [plural] нестабильных
       *[male] нестабильного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] нестабильной
        [neuter] нестабильному
        [plural] нестабильным
       *[male] нестабильному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] нестабильную
        [neuter] нестабильное
        [plural] нестабильные
       *[male] нестабильный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] нестабильной
        [neuter] нестабильным
        [plural] нестабильными
       *[male] нестабильным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] нестабильной
        [neuter] нестабильном
        [plural] нестабильных
       *[male] нестабильном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
it-seems-to-be-collapsing-in-on = { CAPITALIZE($a1) } Похоже, она схлопывается внутрь себя.
# machine draft
supermatter-charged = заряженная суперматерией { $a1 }
    .gen = заряженной суперматерией { CASE($a1, "gen") }
    .dat = заряженной суперматерией { CASE($a1, "dat") }
    .acc = заряженную суперматерией { CASE($a1, "acc") }
    .ins = заряженной суперматерией { CASE($a1, "ins") }
    .pre = заряженной суперматерией { CASE($a1, "pre") }
    .gender = female
# machine draft
it-glows-fiercely-with-inner-fire = { CAPITALIZE($a1) } Внутри неё яростно пылает огонь.
