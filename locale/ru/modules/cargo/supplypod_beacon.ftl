# machine draft
it-looks-like-it-has-a-few = Похоже, у него есть несколько анкерных болтов.
# machine draft
is-not-currently-linked-to-an-express = { CAPITALIZE(CASE($a1, "nom")) } сейчас не привязан к консоли экспресс-поставок.
# machine draft
alt-click-to-unlink-it-from-the = Alt-клик, чтобы отвязать от консоли экспресс-поставок.
# machine draft
linked-to = { CAPITALIZE(CASE($a1, "nom")) } связан{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } с { CASE($a2, "ins") }.
# machine draft
there-is-no-linked-console = Нет подключённой консоли.
