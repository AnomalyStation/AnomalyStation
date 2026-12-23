# machine draft
you-have-the-following-vine-mutations = {" "}У вас есть следующие мутации лоз:
# machine draft
has-borne-fruit = { CAPITALIZE(CASE($a1, "nom")) } принёс{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } плоды!
# machine draft
has-not-borne-fruit-yet = { CAPITALIZE(CASE($a1, "nom")) } ещё не плодоносил!
# machine draft
venus-human-trap = Венерина людоловка
