// Что делает:
// 1. присылает письмо с каждым новым отчётом из формы «Kerb Navigator: problem reports», вместе с логом, на адрес
//    того, кто запустил скрипт, и письмо о каждом новом отзыве из таблицы «Kerb Navigator Rating»;
// 2. защищает таблицы отчётов и отзывов: перед = + - @ в начале ответа, а также после «;», табуляции и перевода
//    строки ставится «> ». Форму может заполнить кто угодно, и такой текст после выгрузки в CSV Excel принял бы за
//    формулу. Апостроф не годится: Google Таблицы его не хранят, и в выгрузке его не будет.
// Как запустить: script.google.com, вставить этот файл, выбрать функцию setupReportMail, «Выполнить», дать доступ.
// Повторный запуск вторых триггеров не создаёт.
var FORM_ID = '16Zc-snqQw2aCrp0ggNMFMhm0_2h4qSggzaVBdNpsYFE';
// Таблица «Kerb Navigator Rating», вкладки всех форм отзывов. Адрес доступа не даёт: таблица открыта только автору.
var RATING_TABLE_ID = '1jEIdLEIFu2nggBI06ro3cp8tiO2YvjcJAJJlZ4A_ALs';

function setupReportMail() {
  ScriptApp.getProjectTriggers().forEach(function (trigger) {
    var handler = trigger.getHandlerFunction();
    if (handler === 'sendReport' || handler === 'guardRow') {
      ScriptApp.deleteTrigger(trigger);
    }
  });
  var form = FormApp.openById(FORM_ID);
  ScriptApp.newTrigger('sendReport').forForm(form).onFormSubmit().create();
  Logger.log('Отчёты будут приходить на ' + Session.getEffectiveUser().getEmail());

  // Таблица отчётов берётся у самой формы; без неё защищать нечего.
  [form.getDestinationId(), RATING_TABLE_ID].forEach(function (id) {
    var table = SpreadsheetApp.openById(id);
    ScriptApp.newTrigger('guardRow').forSpreadsheet(table).onFormSubmit().create();
    Logger.log('Защита от формул включена в таблице «' + table.getName() + '»');
  });
}

// Всё, что Excel может принять за начало ячейки: начало ответа и каждое место после «;» (так он делит CSV при
// русских и польских настройках), табуляции и перевода строки. Пробелы и кавычки перед знаком не спасают.
// \uFF1D и соседние - те же знаки в полной ширине, их набирает японская раскладка.
// 2026-12-25: раньше смотрели только на начало ответа, и «привет;=1+1» проходил.
var FORMULA_START = /(^|[;\t\r\n])(?=[ \u00a0\u3000"']*[=+\-@\uFF1D\uFF0B\uFF0D\uFF20])/g;

// Больше в ячейку не входит: длинный ответ вместе с добавленными «> » не записался бы и остался бы без защиты.
var CELL_LIMIT = 50000;

// Меняются только ячейки с присланными ответами: формулы, которые автор сам дописал рядом, остаются формулами.
function guardRow(e) {
  var range = e.range;
  var titles = range.getSheet().getRange(1, range.getColumn(), 1, range.getNumColumns()).getValues()[0];
  titles.forEach(function (title, column) {
    var sent = e.namedValues[title];
    var safe = sent && sent[0].replace(FORMULA_START, '$1> ');
    if (sent && safe !== sent[0]) {
      range.getCell(1, column + 1).setValue(safe.slice(0, CELL_LIMIT));
    }
  });

  // Письмо об отзыве шлёт этот же триггер: новый пришлось бы создавать запуском setupReportMail, а так код
  // достаточно вставить и сохранить (2026-12-25). Отчёты сюда не попадают: о них пишет sendReport.
  if (range.getSheet().getParent().getId() !== RATING_TABLE_ID) {
    return;
  }
  var lines = titles.filter(function (title) { return e.namedValues[title]; }).map(function (title) {
    return title.trim() + ': ' + e.namedValues[title][0];  // в названиях вопросов форм оценки есть лишние пробелы
  });
  MailApp.sendEmail(Session.getEffectiveUser().getEmail(), 'Kerb Navigator: новый отзыв', lines.join('\n\n'));
}

function sendReport(e) {
  var answers = {};
  var body = e.response.getItemResponses().map(function (item) {
    var title = item.getItem().getTitle();
    answers[title] = item.getResponse();
    return title + ': ' + item.getResponse();
  }).join('\n\n');
  MailApp.sendEmail(Session.getEffectiveUser().getEmail(),
    (answers.Mod || 'Mod') + ' ' + (answers.Version || '') + ': отчёт о проблеме', body);
}
