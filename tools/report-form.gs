// Создаёт Google Форму для «Сообщить о проблеме» (plugin/src/KerbNavigator.Plugin/Ui/FeedbackPage.cs).
// Как запустить: script.google.com - «Новый проект», вставить этот файл, «Выполнить», дать доступ к своим формам.
// В журнале выполнения будет ссылка с заполненными ответами: из неё берутся адрес формы и номера полей.
// Запускать один раз: каждый запуск создаёт новую форму.
function createReportForm() {
  var form = FormApp.create('Kerb Navigator: problem reports');
  // Мод шлёт ответ без входа в Google: ни входа, ни сбора почты.
  form.setCollectEmail(false);
  try { form.setRequireLogin(false); } catch (e) {} // есть только у организаций
  try { form.setPublished(true); } catch (e) {} // новые формы ещё надо опубликовать

  // Порядок важен: в ссылке номера полей идут так же, а значения ниже называют их.
  var fields = [
    ['Mod', false], ['Version', false], ['KSP', false], ['Language', false],
    ['Text', true], ['Contact', false], ['Log', true]
  ];
  var response = form.createResponse();
  fields.forEach(function (field) {
    var item = field[1] ? form.addParagraphTextItem() : form.addTextItem();
    item.setTitle(field[0]);
    response.withItemResponse(item.createResponse(field[0]));
  });

  Logger.log('Ссылка с заполненными ответами:\n' + response.toPrefilledUrl());
  Logger.log('Редактировать форму и смотреть ответы:\n' + form.getEditUrl());
}
