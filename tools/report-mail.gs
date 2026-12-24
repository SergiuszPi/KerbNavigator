// Два дела для каждого нового отчёта из формы «Kerb Navigator: problem reports»:
// 1. письмо с отчётом целиком, вместе с логом, на адрес того, кто запустил скрипт;
// 2. защита таблицы: текст, начинающийся с = + - @, получает в начале «> ». Форму может заполнить кто угодно,
//    и такой текст после выгрузки в CSV Excel принял бы за формулу. Апостроф не годится: Google Таблицы его
//    не хранят, и в выгрузке его не будет.
// Как запустить: script.google.com, вставить этот файл, выбрать функцию setupReportMail, «Выполнить», дать доступ.
// Повторный запуск вторых триггеров не создаёт.
var FORM_ID = '16Zc-snqQw2aCrp0ggNMFMhm0_2h4qSggzaVBdNpsYFE';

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

  // Таблица ответов берётся у самой формы; без неё защищать нечего.
  var table = SpreadsheetApp.openById(form.getDestinationId());
  ScriptApp.newTrigger('guardRow').forSpreadsheet(table).onFormSubmit().create();
  Logger.log('Защита от формул включена в таблице «' + table.getName() + '»');
}

function guardRow(e) {
  var range = e.range;
  var values = range.getValues()[0];
  var formulas = range.getFormulas()[0];
  values.forEach(function (value, column) {
    var text = formulas[column] || value;
    if (typeof text === 'string' && /^[=+\-@\t\r]/.test(text)) {
      range.getCell(1, column + 1).setValue('> ' + text);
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
