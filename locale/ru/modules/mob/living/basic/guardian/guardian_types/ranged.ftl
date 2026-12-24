# machine draft
must-not-be-manifested = нельзя быть проявленным!
# machine draft
need-to-be-in-ranged-mode = нужен режим дальнего боя!
# machine draft
snare-deployed = ловушка установлена
# machine draft
you-activate-your-night-vision = Вы включаете ночное зрение.
# machine draft
you-increase-your-night-vision = Вы усиливаете ночное зрение.
# machine draft
you-maximize-your-night-vision = Вы выводите ночное зрение на максимум.
# machine draft
you-deactivate-your-night-vision = Вы отключаете ночное зрение.
# machine draft
you-enter-scouting-mode = Вы переходите в режим разведки.
# machine draft
you-return-to-your-normal-mode = Вы возвращаетесь в обычный режим.
# machine draft
choose-a-snare-to-replace = Выберите ловушку для замены.
# machine draft
remove-snare = Убрать ловушку
# machine draft
has-crossed = { CAPITALIZE(CASE($a1, "nom")) } пересека{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    } { CASE($a2, "acc") }.
# machine draft
snare = ловушка «{ $a1 }» ({ $a2 })
    .gen = ловушки «{ $a1 }» ({ $a2 })
    .dat = ловушке «{ $a1 }» ({ $a2 })
    .acc = ловушку «{ $a1 }» ({ $a2 })
    .ins = ловушкой «{ $a1 }» ({ $a2 })
    .pre = ловушке «{ $a1 }» ({ $a2 })
    .gender = female
