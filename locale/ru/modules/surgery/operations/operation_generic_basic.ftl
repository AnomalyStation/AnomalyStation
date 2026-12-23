# BandaStation: code/modules/surgery/operations/operation_generic.dm
any-sharp-edged-item = Любой острый предмет
# BandaStation: code/modules/surgery/operations/operation_generic_basic.dm
the-patient-must-not-have-complex-anatom = у пациента не должно быть сложной анатомии
# BandaStation: code/modules/surgery/operations/operation_generic_basic.dm
you-begin-to-make-an-incision-in = Вы начинаете делать разрез на { CASE($a1, "gen") }...
# BandaStation: code/modules/surgery/operations/operation_generic_basic.dm
begins-to-make-an-incision-in = { CAPITALIZE($a1) } начинает делать разрез на { CASE($a2, "gen") }.
# BandaStation: code/modules/surgery/operations/operation_generic_basic.dm
you-feel-a-sharp-stabbing-sensation = Вы испытываете острое колющее ощущение!
# BandaStation: code/modules/surgery/operations/operation_generic.dm
any-sharp-edged-item-with-decent-force = Любой острый предмет, требующий усилия
# BandaStation: code/modules/surgery/operations/operation_generic_basic.dm
you-begin-to-saw-through-s-bones = Вы начинаете пилить кости в { CASE($a1, "gen") }...
# BandaStation: code/modules/surgery/operations/operation_generic_basic.dm
begins-to-saw-through-s-bones = { CAPITALIZE($a1) } начинает пилить кости в { CASE($a2, "gen") }.
# BandaStation: code/modules/surgery/operations/operation_generic_basic.dm
you-feel-a-horrid-ache-spread-through = Вы чувствуете, как ужасная боль разливается по твоим внутренностям!
# BandaStation: code/modules/surgery/operations/operation_generic_basic.dm
you-saw-open = Вы распилили кости { CASE($a1, "gen") }.
# BandaStation: code/modules/surgery/operations/operation_generic_basic.dm
saws-open = { CAPITALIZE($a1) } распилил кости { CASE($a2, "gen") }!
# BandaStation: code/modules/surgery/operations/operation_generic_basic.dm
it-feels-like-something-just-broke = Вы чувстуете, будто что-то сломалось!
# BandaStation: code/modules/surgery/operations/operation_generic.dm
any-heat-source = Любой источник тепла
# BandaStation: code/modules/surgery/operations/operation_generic_basic.dm
you-begin-to-mend-the-incision-in = Вы начинаете прижигать разрез на { CASE($a1, "gen") }...
# BandaStation: code/modules/surgery/operations/operation_generic_basic.dm
begins-to-mend-the-incision-in = { CAPITALIZE($a1) } начинает прижигать разрез на { CASE($a2, "gen") }.
# machine draft
you-are-being = Вас { $a1 ->
        [pinched] сшивают
       *[burned] прижигают
    }!
# BandaStation: code/modules/surgery/operations/operation_generic.dm
pinched = сшивать
# BandaStation: code/modules/clothing/clothing.dm
burned = прогорает
