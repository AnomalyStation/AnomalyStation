# machine draft
sleeps-soundly-sleep-tight-disky = { CAPITALIZE(CASE($a1, "nom")) } крепко спит. Спи спокойно, диск.
# machine draft
the-serial-numbers-on-are-incorrect = Серийные номера на { CASE($a1, "pre") } неверны.
# machine draft
looks-like-just-bitten-into-something-im = { CAPITALIZE(CASE($a1, "nom")) } выглядит так, будто только что откусил{ GENDER($a1) ->
         [female] {"а"}
         [neuter] {"о"}
         [plural] {"и"}
        *[male] {""}
    } что-то важное.
# machine draft
wait-is-this-the-nuke-disk = Погодите, это диск ядерной аутентификации?
# machine draft
wait-what = Подождите... что?
# machine draft
captures = { CAPITALIZE(CASE($a1, "nom")) } захватывает { CASE($a2, "acc") }!
# machine draft
youve-got-the-disk-defend-it-with = У вас диск! Защищайте его жизнью!
# machine draft
is-going-delta-it-looks-like-trying = { CAPITALIZE(CASE($a1, "nom")) } уходит в дельту! Похоже на попытку самоубийства!
# machine draft
is-destroyed-by-the-nuclear-blast = { CAPITALIZE(CASE($a1, "nom")) } уничтожен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } ядерным взрывом!
