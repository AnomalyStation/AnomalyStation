# machine draft
weve-recently-acquired-a-fine-from-a = Недавно мы приобрели отличный { CASE($a1, "acc") } с одной из станций поблизости, хе-хе...
# machine draft
for-a-limited-time-were-offering-this = Только на ограниченное время мы предлагаем вам купить (выкупить) { CASE($a1, "acc") }.
# machine draft
may-be-delivered-handcuffed-for-safety-o = { WORD($a1) } { GENDER($a1) ->
        [plural] могут быть доставлены
       *[other] может быть доставлен
    } в наручниках, разумеется, для безопасности.
# machine draft
a-appears = { CAPITALIZE(CASE($a1, "nom")) } появляется { $a2 }!
# BandaStation: code/__DEFINES/inventory.dm
in-your-hands = в руках
# BandaStation: code/datums/quirks/_quirk.dm
at-your-feet = у ваших ног
# machine draft
you-have-been-bought-back-to-the = Вас <u>выкупили</u> обратно на станцию. Будьте благодарны тому, кто досрочно вытащил вас из камеры предварительного заключения.
# machine draft
if-youre-looking-for-a-recently-stolen = Если вы ищете недавно похищенного ({ $a1 }), вы пришли по адресу.
# machine draft
disclaimer-the-offer-will-expire-once-th = {" "}ОТКАЗ ОТ ОТВЕТСТВЕННОСТИ: предложение аннулируется, как только существо вернётся на станцию.
