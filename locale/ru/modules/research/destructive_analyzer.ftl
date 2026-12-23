# machine draft
to-remove-loaded-item-inside = <b>ЛКМ</b>, чтобы вынуть загруженный предмет.
# machine draft
an-item-can-be-loaded-inside-via = Загрузить предмет внутрь: <b>ЛКМ</b>.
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
# machine draft
already-busy = уже занято!
# machine draft
insert-item = Вставить предмет
# machine draft
remove-item = Вынуть предмет
