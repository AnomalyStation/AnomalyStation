# machine draft
it-is-flickering-gently-with-harmless-le = Слабо мерцает безобидным уровнем электрической активности.
# machine draft
it-is-glowing-brightly-with-medium-level = Ярко светится от среднего уровня электрической активности.
# machine draft
it-is-glowing-alarmingly-with-high-level = Тревожно сияет от высокого уровня электрической активности.
# machine draft
it-is-radiating-with-massive-levels-of = Излучает огромные объёмы электрической активности!
# machine draft
it-seems-too-overcroweded-to-properly-re = Похоже, здесь слишком тесно для нормального размножения!
# machine draft
slime = { $a1 ->
        [adamantine] адамантиновый
        [black] чёрный
        [blue] синий
        [bluespace] блюспейсовый
        [cerulean] лазурный
        [dark-blue] тёмно-синий
        [dark-purple] тёмно-фиолетовый
        [gold] золотой
        [green] зелёный
        [grey] серый
        [light-pink] светло-розовый
        [metal] металлический
        [oil] масляный
        [orange] оранжевый
        [pink] розовый
        [purple] фиолетовый
        [pyrite] пиритовый
        [rainbow] радужный
        [red] красный
        [sepia] сепиевый
        [silver] серебристый
        [yellow] жёлтый
       *[other] { $a1 }
    } { $a2 ->
        [baby] молодой
       *[adult] взрослый
    } слайм ({ $a3 })
    .gen = { $a1 ->
        [adamantine] адамантинового
        [black] чёрного
        [blue] синего
        [bluespace] блюспейсового
        [cerulean] лазурного
        [dark-blue] тёмно-синего
        [dark-purple] тёмно-фиолетового
        [gold] золотого
        [green] зелёного
        [grey] серого
        [light-pink] светло-розового
        [metal] металлического
        [oil] масляного
        [orange] оранжевого
        [pink] розового
        [purple] фиолетового
        [pyrite] пиритового
        [rainbow] радужного
        [red] красного
        [sepia] сепиевого
        [silver] серебристого
        [yellow] жёлтого
       *[other] { $a1 }
    } { $a2 ->
        [baby] молодого
       *[adult] взрослого
    } слайма ({ $a3 })
    .dat = { $a1 ->
        [adamantine] адамантиновому
        [black] чёрному
        [blue] синему
        [bluespace] блюспейсовому
        [cerulean] лазурному
        [dark-blue] тёмно-синему
        [dark-purple] тёмно-фиолетовому
        [gold] золотому
        [green] зелёному
        [grey] серому
        [light-pink] светло-розовому
        [metal] металлическому
        [oil] масляному
        [orange] оранжевому
        [pink] розовому
        [purple] фиолетовому
        [pyrite] пиритовому
        [rainbow] радужному
        [red] красному
        [sepia] сепиевому
        [silver] серебристому
        [yellow] жёлтому
       *[other] { $a1 }
    } { $a2 ->
        [baby] молодому
       *[adult] взрослому
    } слайму ({ $a3 })
    .acc = { $a1 ->
        [adamantine] адамантинового
        [black] чёрного
        [blue] синего
        [bluespace] блюспейсового
        [cerulean] лазурного
        [dark-blue] тёмно-синего
        [dark-purple] тёмно-фиолетового
        [gold] золотого
        [green] зелёного
        [grey] серого
        [light-pink] светло-розового
        [metal] металлического
        [oil] масляного
        [orange] оранжевого
        [pink] розового
        [purple] фиолетового
        [pyrite] пиритового
        [rainbow] радужного
        [red] красного
        [sepia] сепиевого
        [silver] серебристого
        [yellow] жёлтого
       *[other] { $a1 }
    } { $a2 ->
        [baby] молодого
       *[adult] взрослого
    } слайма ({ $a3 })
    .ins = { $a1 ->
        [adamantine] адамантиновым
        [black] чёрным
        [blue] синим
        [bluespace] блюспейсовым
        [cerulean] лазурным
        [dark-blue] тёмно-синим
        [dark-purple] тёмно-фиолетовым
        [gold] золотым
        [green] зелёным
        [grey] серым
        [light-pink] светло-розовым
        [metal] металлическим
        [oil] масляным
        [orange] оранжевым
        [pink] розовым
        [purple] фиолетовым
        [pyrite] пиритовым
        [rainbow] радужным
        [red] красным
        [sepia] сепиевым
        [silver] серебристым
        [yellow] жёлтым
       *[other] { $a1 }
    } { $a2 ->
        [baby] молодым
       *[adult] взрослым
    } слаймом ({ $a3 })
    .pre = { $a1 ->
        [adamantine] адамантиновом
        [black] чёрном
        [blue] синем
        [bluespace] блюспейсовом
        [cerulean] лазурном
        [dark-blue] тёмно-синем
        [dark-purple] тёмно-фиолетовом
        [gold] золотом
        [green] зелёном
        [grey] сером
        [light-pink] светло-розовом
        [metal] металлическом
        [oil] масляном
        [orange] оранжевом
        [pink] розовом
        [purple] фиолетовом
        [pyrite] пиритовом
        [rainbow] радужном
        [red] красном
        [sepia] сепиевом
        [silver] серебристом
        [yellow] жёлтом
       *[other] { $a1 }
    } { $a2 ->
        [baby] молодом
       *[adult] взрослом
    } слайме ({ $a3 })
    .gender = male
# machine draft
not-tasty = невкусно!
# machine draft
shocks = { CAPITALIZE(CASE($a1, "nom")) } бьёт током { CASE($a2, "acc") }!
# machine draft
shocks-you = { CAPITALIZE(CASE($a1, "nom")) } бьёт вас током!
# machine draft
fails-to-hurt = { CAPITALIZE(CASE($a1, "nom")) } не может навредить { CASE($a2, "dat") }!
# machine draft
failed-to-hurt-you = { CAPITALIZE(CASE($a1, "nom")) } не смо{ GENDER($a1) ->
        [female] гла
        [neuter] гло
        [plural] гли
       *[other] г
    } вам навредить!
# machine draft
pulls-off = { CAPITALIZE(CASE($a1, "nom")) } отрывает { CASE($a2, "acc") }!
# machine draft
you-pull-off = Вы отрываете { CASE($a1, "acc") }!
# machine draft
shudders-its-mutated-core-consuming-the = { CAPITALIZE(CASE($a1, "nom")) } содрогается: мутировавшее ядро пожирает остальное тело!
# machine draft
the-mutated-core-shudders-and-collapses = Мутировавшее ядро содрогается и растекается лужей, не в силах сохранить форму.
