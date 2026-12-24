# BandaStation: code/__HELPERS/roundend.dm
the-round-has-ended = <BR><BR><BR>Раунд закончился.
# machine draft
the-round-is-over-you-are-now = Раунд окончен! Теперь вы видимы для живых.
# BandaStation: code/__HELPERS/roundend.dm
at-the-end-of-the-round = в конце раунда
# machine draft
when-it-was = когда ИИ был { $a1 }
# BandaStation: code/__HELPERS/roundend.dm
deactivated = деактивирован
# BandaStation: code/__HELPERS/roundend.dm
total-law-changes = <b>Количество смен законов: { $a1 }</b>
# BandaStation: code/__HELPERS/roundend.dm
s-minions-were = <br>Слугами <b>{ $a1 }</b> были:
# machine draft
played-by = <b>{ $a1 }</b> (Игрок: <b>{ $a2 }</b>){ $a3 }{ $a4 }
# BandaStation: code/__HELPERS/roundend.dm
deactivated-2 = (деактивирован)
# machine draft
played-by-its-laws-were = { $a1 }<b>{ $a2 }</b> (игрок: <b>{ $a3 }</b>) { $a4 } Его законы были такими:
# machine draft
as-an-ai-less-borg = { CAPITALIZE(CASE($a1, "nom")) } как киборг без ИИ!
# BandaStation: code/__HELPERS/roundend.dm
survived = выжил
# BandaStation: code/__HELPERS/roundend.dm
unable-to-survive = Не пережил
# BandaStation: code/__HELPERS/roundend.dm
the-following-people-made-it-out-as = <div class='panel stationborder'><span class='header'>Следующие игроки стали случайными хардкорными персонажами:</span>
# BandaStation: code/__HELPERS/roundend.dm
with-a-hardcore-random-score-of = <li>{ $a1 } с хардкорным случайным счетом в { $a2 }</li>
# BandaStation: code/__HELPERS/roundend.dm
achievement-get = <span class='header'>Получены достижения!</span><BR>
# BandaStation: code/__HELPERS/roundend.dm
total-achievements-earned = <span class='infoplain'>Общее количество заработанных достижений: <B>{ $a1 }!</B></span><BR>
# BandaStation: code/__HELPERS/roundend.dm
was-who-earned-the-achievement-at = <BR>{ $a1 } был <b>{ $a2 }</b> и заработал достижение { $a3 } в { $a4 }!<BR>
# BandaStation: code/__HELPERS/roundend.dm
medal-commendations = Награждение медалями:
# BandaStation: code/__HELPERS/roundend.dm
station-economic-summary = <div class='panel stationborder'><span class='header'>Экономическая сводка станции:</span><br>
# BandaStation: code/__HELPERS/roundend.dm
service-statistics = <span class='service'>Статистика обслуживания:</span><br>
# machine draft
the-served-customer-and-made = { CAPITALIZE($a1) } обслужил { $a2 } { $a2 ->
        [one] гостя
        [few] гостей
       *[many] гостей
    } и заработал { $a3 } { $a3 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }.<br>
# machine draft
in-total-they-earned = В общем заработано { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }{ $a3 }<br>
# BandaStation: code/__HELPERS/roundend.dm
service-did-not-earn-any = Обслуживание не заработало кредитов...
# BandaStation: code/__HELPERS/roundend.dm
centcom-is-displeased-come-on-service-su = Центральное командование недовольно. Отдел обслуживания, вы однозначно можете работать лучше, чем в эту смену.
# BandaStation: code/__HELPERS/roundend.dm
centcom-is-satisfied-with-services-job-t = Центральное командование довольно работой отдела обслуживания за эту смену.
# BandaStation: code/__HELPERS/roundend.dm
centcom-is-incredibly-impressed-with-ser = <span class='reallybig greentext'>Центральное командование впечатлено проделанной работой отделом обслуживания! Вот это команда!</span><br>
# BandaStation: code/__HELPERS/roundend.dm
general-statistics = <b>Общая статистика:</b><br>
# machine draft
there-were-collected-by-crew-this-shift = В эту смену экипаж собрал { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }.<br>
# machine draft
an-average-of-were-collected = В среднем было собрано { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }.<br>
# machine draft
the-most-affluent-crew-member-at-shift = Самым богатым членом экипажа в конце смены был <b>{ $a1 } с { $a2 } кр.</b>!</div>
# BandaStation: code/__HELPERS/roundend.dm
somehow-nobody-made-any-money-this-shift = Каким-то образом, никто не смог заработать кредитов за эту смену...</div>
# BandaStation: code/__HELPERS/roundend.dm
the-crew-delivered-and-opened-pieces-of = Экипаж доставил и вскрыл { $a1 } почтовые отправления{ $a2 }<br>
# BandaStation: code/__HELPERS/roundend.dm
show-roundend-report-again = <a href='byond://?src={ $a1 };report=1'>Показать итоги раунда снова</a>
# machine draft
played-by-s-laws-were = Законы <b>{ $a1 }</b> (игрок: <b>{ $a2 }</b>) { $a3 }:
# machine draft
was-the-rigors-of-being-a-cyborg = { $a1 } тяготы жизни киборга без ИИ.
