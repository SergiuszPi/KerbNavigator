// Что делает:
// 1. присылает письмо с каждым новым отчётом из формы «Kerb Navigator: problem reports», вместе с логом, на адрес
//    того, кто запустил скрипт;
// 2. защищает таблицы отчётов и отзывов: текст, начинающийся с = + - @, получает в начале «> ». Форму может
//    заполнить кто угодно, и такой текст после выгрузки в CSV Excel принял бы за формулу. Апостроф не годится:
//    Google Таблицы его не хранят, и в выгрузке его не будет.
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

// Меняются только ячейки с присланными ответами: формулы, которые автор сам дописал рядом, остаются формулами.
function guardRow(e) {
  var range = e.range;
  var titles = range.getSheet().getRange(1, range.getColumn(), 1, range.getNumColumns()).getValues()[0];
  titles.forEach(function (title, column) {
    var sent = e.namedValues[title];
    if (sent && /^[=+\-@\t\r]/.test(sent[0])) {
      range.getCell(1, column + 1).setValue('> ' + sent[0]);
    }
  });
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
