# machine draft
database-cables-refreshing-please-wait-a = Кабели базы данных обновляются. Пожалуйста, подождите.
# machine draft
not-enough-time-has-passed-since-the = С момента последней публикации новостей прошло недостаточно времени. Подождите.
# machine draft
no-news-network-found-on-station-abortin = Новостная сеть на станции не найдена. Отмена.
# machine draft
the-official-station-book-club = Официальный книжный клуб станции!
# machine draft
no-nearby-scanner-detected-aborting = Ближайший сканер не обнаружен. Отмена.
# machine draft
already-connected = уже подключено!
# machine draft
scanner-connected = сканер подключён
# machine draft
lets-out-a-low-short-blip = { CAPITALIZE(CASE($a1, "nom")) } издаёт низкий короткий сигнал.
# machine draft
forbidden-knowledge-unlocked = запретное знание открыто
# machine draft
your-sanity-barely-endures-the-seconds-s = Ваш рассудок едва выдерживает секунды, проведённые в окне просмотра хранилища. Единственное, что напоминает вам об этом после, - зловещий кинжал на столе. Вы даже не помните, откуда он взялся...
# machine draft
stares-at-the-blank-screen-for-a = { CAPITALIZE(CASE($a1, "nom")) } несколько мгновений смотрит на пустой экран, { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } лицо застыло от страха. Когда { GENDER($a3) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } наконец очну{ GENDER($a3) ->
       *[male] лся
        [female] лась
        [neuter] лось
        [plural] лись
    }, { GENDER($a5) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } выгляд{ GENDER($a5) ->
       *[male] ит
        [female] ит
        [neuter] ит
        [plural] ят
    } намного старше.
# machine draft
you-click-off-the-page-in-a = Вы поспешно закрываете страницу, и аппарат гудит как прежде, вкладка исчезла...
# machine draft
no-nearby-scanner-detected = Ближайший сканер не обнаружен.
# machine draft
no-cached-book-found-aborting-upload = Кэшированная книга не найдена. Загрузка отменена.
# machine draft
connection-to-archive-has-been-severed-a = Связь с Архивом разорвана. Прерывание.
# machine draft
no-title-detected-aborting = Название не обнаружено. Отмена
# machine draft
no-author-detected-aborting = Автор не обнаружен. Отмена
# machine draft
no-content-detected-aborting = Содержимое не обнаружено. Отмена
# machine draft
database-error-encountered-uploading-to = Обнаружена ошибка базы данных при загрузке в Архив
# machine draft
printer-currently-unavailable-please-wai = Принтер сейчас недоступен, пожалуйста, подождите.
# machine draft
printer-error-failed-to-print-document-0 = ОШИБКА ПРИНТЕРА! Не удалось напечатать документ (0x0000000F)
# machine draft
this-book-is-already-in-my-internal = Эта книга уже есть в моём внутреннем кэше
# machine draft
scanned = просканировано
# machine draft
unknown-author = неизвестный автор
# machine draft
no-id-detected-please-scan-your-id = ID не обнаружена. Отсканируйте свою ID-карту, если хотите получить признание за эту книгу. Иначе снова введите ваш документ.
# machine draft
loads-some-paper-into = { CAPITALIZE(CASE($a1, "nom")) } загружает немного бумаги в { CASE($a2, "acc") }.
# machine draft
you-load-some-paper-into = Вы загружаете немного бумаги в { CASE($a1, "acc") }.
# machine draft
begins-to-hum-as-it-warms-up = { CAPITALIZE(CASE($a1, "nom")) } начинает гудеть, разогревая печатные барабаны.
# machine draft
whirs-as-it-prints-and-binds-a = { CAPITALIZE(CASE($a1, "nom")) } жужжит, печатая и переплетая новую книгу.
# machine draft
print-job = Задание печати №{ $a1 }
# machine draft
upload-complete-your-uploaded-title-is-n = Загрузка завершена. Загруженная вами книга теперь доступна в новостных терминалах станции.
# machine draft
upload-complete-uploaded-title-will-be-a = Загрузка завершена. Скоро загруженную книгу можно будет напечатать
# machine draft
s-printer-hums-as-it-produces-a = Принтер { CASE($a1, "gen") } гудит и выдаёт полностью переплетённую книгу. Как он это сделал?
# machine draft
the-book-binder-is-busy-please-wait = Переплётная машина занята. Дождитесь окончания предыдущей операции.
# machine draft
book = книга: { $a1 }
    .gen = книги: { $a1 }
    .dat = книге: { $a1 }
    .acc = книгу: { $a1 }
    .ins = книгой: { $a1 }
    .pre = книге: { $a1 }
    .gender = female
