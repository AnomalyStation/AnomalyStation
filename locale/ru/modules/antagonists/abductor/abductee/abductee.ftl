# machine draft
your-mind-snaps = <b>Ваш разум ломается!</b>
# machine draft
you-cant-remember-how-you-got-here = <b>Вы не помните, как сюда попали...</b>
# machine draft
someone = { CAPITALIZE($a1) } кого-нибудь.
# machine draft
you-know-that-has-perished-hold-a = Вы знаете, что { CASE($a1, "nom") } { GENDER($a1) ->
        [female] погибла
        [neuter] погибло
        [plural] погибли
       *[other] погиб
    }. Проведите спиритический сеанс, чтобы призвать { CASE($a2, "acc") } из мира духов.
# machine draft
ignore-anything-in-a-set-of-they = Игнорируйте всё, что идёт наборами по { $a1 }, — этого не существует.
