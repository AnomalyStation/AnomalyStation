# machine draft
oh-ye-gods-is-ruined-but-what = О боги! { CAPITALIZE(CASE($a1, "nom")) } испорчен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }! Но что если...?
# machine draft
rattles-a-length-of-chain = { CAPITALIZE(CASE($a1, "nom")) } гремит куском цепи.
# machine draft
spews-out-a-glob-of-ectoplasm = { CAPITALIZE(CASE($a1, "nom")) } выплёвывает комок эктоплазмы!
# machine draft
starts-to-eat-in-one-bite-it = { CAPITALIZE(CASE($a1, "nom")) } начинает есть { CASE($a2, "acc") } в один укус, похоже на попытку самоубийства!
