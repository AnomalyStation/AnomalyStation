# machine draft
is-creamed-by = { CAPITALIZE(CASE($a1, "nom")) } залит{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } кремом из { CASE($a2, "gen") }!
# machine draft
youve-been-creamed-by = Вас закидал кремом { CASE($a1, "nom") }!
# machine draft
exceptional-plump-pie = превосходный пирог из толстошлемника
    .gen = превосходного пирога из толстошлемника
    .dat = превосходному пирогу из толстошлемника
    .acc = превосходный пирог из толстошлемника
    .ins = превосходным пирогом из толстошлемника
    .pre = превосходном пироге из толстошлемника
    .gender = male
# machine draft
microwave-is-taken-by-a-fey-mood = Микроволновку охватило загадочное настроение! Она приготовила превосходный пирог из толстошлемника!
# machine draft
slice = Нарезать
