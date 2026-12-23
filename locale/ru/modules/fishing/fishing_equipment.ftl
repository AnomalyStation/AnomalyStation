# machine draft
theres-slotted-into-it = В него вставлен { $a1 }.
# machine draft
a-adds-a-chance-for-your-catch-3 = &bull; { CAPITALIZE(CASE($a1, "nom")) } повышает шанс, что ваш улов будет приготовлен.
# machine draft
a-adds-a-chance-to-catch-haunted = &bull; { CAPITALIZE(CASE($a1, "nom")) } добавляет шанс поймать призрачную рыбу.
# machine draft
a-reduces-the-bobbers-overall-bounciness = &bull; { CAPITALIZE(CASE($a1, "nom")) } уменьшает общую подвижность поплавка.
# machine draft
unmentioned-cores-likely-have-no-unique = &bull; Не упомянутые ядра, вероятно, не дают уникального эффекта при применении.
# machine draft
no-core-effect = нет эффекта ядра!
# machine draft
slowly-rises-upward-flopping-menacingly = { CAPITALIZE(CASE($a1, "nom")) } медленно поднимается вверх, зловеще болтаясь в воздухе...
# machine draft
settles-to-the-floor-looking-like-a = { CAPITALIZE(CASE($a1, "nom")) } оседает на пол, снова выглядя как обычная рыба...
# machine draft
already-has-a-core = уже есть ядро!
# BandaStation: code/modules/surgery/organs/internal/heart/heart_anomalock.dm
core-installed = ядро установлено
# BandaStation: code/modules/surgery/organs/internal/heart/heart_anomalock.dm
core-removed = ядро извлечено
# machine draft
the-hook-on-your-fishing-rod-wasnt = Крючок вашей удочки не предназначен для обычной рыбалки, поэтому для неё он бесполезен!
# machine draft
while-fishing-you-can-hold-the-right = Во время рыбалки вы можете удерживать <b>правую</b> кнопку мыши, чтобы двигать наживку вниз, а не вверх.
# machine draft
change-fishing-spot = Сменить место рыбалки
# machine draft
to-change-the-selected-fishing-spot-when = { CAPITALIZE(CASE($a1, "nom")) }, чтобы менять выбранное место рыбалки, когда это в руках.
# machine draft
right-click = Правый клик
# machine draft
safeties-disabled = предохранители отключены
# machine draft
you-change-s-selected-fishing-spot-to = Вы меняете выбранное место рыбалки { CASE($a1, "gen") } на { CASE($a2, "acc") }.
# machine draft
i-refuse-to-deploy-in-this-area = Я отказываюсь развёртываться в этой зоне.
# machine draft
the-walls-are-too-close-i-need = Стены слишком близко! Для развёртывания нужна площадь { $a1 }x{ $a2 }.
# machine draft
for-fucks-sake-deploy-me-somewhere-less = Чёрт побери, разверните меня где-нибудь не так далеко!
# machine draft
its-currently-unloaded-insert-a-syringe = Сейчас он не заряжен. Вставьте шприц или инжектор генов рыбы.
# machine draft
its-currently-loaded-with-use-it-to = Сейчас заряжено: { $a1 }. Используйте это, чтобы{" "}
# machine draft
a-gene-from-a-fish-or-aquatic = Здесь можно { $a1 } ген из рыбы или водного существа.
# machine draft
extract = извлечь
# machine draft
the-gene-in-a-fish-or-aquatic = Здесь можно { $a1 } ген в рыбу или водное существо.
# machine draft
inject = ввести
# machine draft
gene-gun-is-empty = генная пушка пуста!
# machine draft
gene-gun-unloaded = генная пушка разряжена
# machine draft
already-has-loaded-in-it = В { CASE($a1, "pre") } уже заряжен { CASE($a2, "nom") }.
# machine draft
cannot-accept-a-syringe-that-isnt-empty = { CAPITALIZE(CASE($a1, "nom")) } не принимает шприц, который не пуст. Сначала опорожните его.
# machine draft
is-stuck-to-your-hands = { CAPITALIZE(CASE($a1, "nom")) } прилип{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } к вашим рукам.
# machine draft
you-load-into = Вы загружаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
is-incompatible-with = { CAPITALIZE(CASE($a1, "nom")) } несовместим{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } с { CASE($a2, "ins") }
# machine draft
cannot-the-deceased = { CAPITALIZE(CASE($a1, "nom")) } не работает с мёртвой рыбой ({ CASE($a3, "nom") }).
# machine draft
extract-traits-from = извлечь признаки из
# machine draft
inject-traits-into = внедрить черты в
# machine draft
has-no-traits-that-can-be-extracted = У { CASE($a1, "gen") } нет черт, которые можно извлечь!
# machine draft
choose-a-trait-to-extract = Выберите черту для извлечения
# machine draft
fish-trait-extraction = Извлечение признаков рыбы
# machine draft
is-not-loaded-with-an-syringe-to = { CAPITALIZE(CASE($a1, "nom")) } не заряжен шприцем для извлечения признаков рыбы.
# machine draft
cannot-extract-traits-from-the-deceased = { CAPITALIZE(CASE($a1, "nom")) } не может извлечь черты из умершего { CASE($a2, "gen") }.
# machine draft
doesnt-seem-to-have-the-trait-anymore = У { CASE($a1, "gen") }, похоже, больше нет черты «{ $a2 }».
# machine draft
injects-with = { CAPITALIZE(CASE($a1, "nom")) } вводит { CASE($a2, "dat") } { CASE($a3, "acc") }.
# machine draft
you-extract-the-trait-into = Вы извлекаете черту "{ $a1 }" в { CASE($a2, "acc") }.
# machine draft
fish-trait-injector = инжектор рыбьих черт ({ $a1 })
# machine draft
cannot-inject-traits-into-the-deceased = { CAPITALIZE(CASE($a1, "nom")) } не может вводить черты умершему { CASE($a2, "dat") }.
# machine draft
you-inject-the-trait-into = Вы вводите черту «{ $a1 }» в { CASE($a2, "acc") }.
# machine draft
a-adds-a-chance-for-your-catch = &bull; { CAPITALIZE(CASE($a1, "nom")) } даёт шанс, что материалы вашего улова изменятся.
# machine draft
a-adds-a-chance-for-your-catch-2 = &bull; { CAPITALIZE(CASE($a1, "nom")) } даёт шанс, что черты или характеристики вашего улова изменятся.
# machine draft
a-adds-a-chance-to-cause-your = &bull; { CAPITALIZE(CASE($a1, "nom")) } даёт шанс, что ваш улов случайным образом увеличится или уменьшится.
# machine draft
a-reduces-the-gravity-of-the-bobber = &bull; { CAPITALIZE(CASE($a1, "nom")) } уменьшает тяжесть поплавка, и он падает медленнее.
# machine draft
a-tiny-print-on-the-side-reads = Сбоку мелким шрифтом написано: «Для отключения предохранителей используйте криптографический секвенсор».
# machine draft
get-these-anchored-objects-out-of-the = Уберите эти закреплённые объекты! Мне нужна площадь { $a1 }x{ $a2 } для развёртывания.
# machine draft
remove-all-cables-and-pipes-around-me = Уберите все кабели и трубы вокруг меня на площади { $a1 }x{ $a2 }, иначе я не развернусь.
# machine draft
you-cant-inject-the-trait-into-either = Нельзя внедрить черту «{ $a1 }» в { CASE($a2, "acc") }: либо эта черта у рыбы уже есть, либо рыба с ней несовместима.
# machine draft
fish-trait-injector-2 = инъектор черт рыб
    .gen = инъектора черт рыб
    .dat = инъектору черт рыб
    .acc = инъектор черт рыб
    .ins = инъектором черт рыб
    .pre = инъекторе черт рыб
    .gender = male
# machine draft
a-single-use-injector-containing-a-speci = Одноразовый инъектор с определённой чертой, который можно применить к любой совместимой с ней (живой) рыбе.
