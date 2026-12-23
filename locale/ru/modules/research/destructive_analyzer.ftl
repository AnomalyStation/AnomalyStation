# machine draft
to-remove-loaded-item-inside = { $a1 }, чтобы вынуть загруженный внутри предмет.
# machine draft
an-item-can-be-loaded-inside-via = Предмет можно загрузить внутрь с помощью { CASE($a1, "gen") }.
# machine draft
is-stuck-to-your-hand-you-cannot = { CAPITALIZE(CASE($a1, "nom")) } прилип{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } к вашей руке, вы не можете положить { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } в { CASE($a2, "acc") }!
# machine draft
you-place-inside = Вы помещаете { CASE($a1, "acc") } внутрь { CASE($a2, "gen") }.
# machine draft
destructive-analysis-failed = Разрушающий анализ не удался!
