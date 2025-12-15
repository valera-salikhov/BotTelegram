using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using System.Collections.Generic;

using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace BotTelegram
{
    class Program
    {
        

        public static string file = "path_to_file_with_responses";

        public static string token = "put_your_bot_token_here";
        public static TelegramBotClient client = new TelegramBotClient(token);

        public static string noAnswer = "no answer";   // вынесты в константы
        public static string getPhoneNumberText = "Не могли бы Вы написать свой номер телефона? Номер должен начинаться со знака \"+\"";  // вынести в отдельные константы
        public static string authorisationRight = "Авторизация прошла успешно!!!";
        public static string authorisationWrong = "Авторизация неуспешна, попробуйте ещё раз ввести номер телефона";

        static async Task Main(string[] args)
        {

            var cts = new CancellationToken();

            var recieveOptions = new ReceiverOptions
            {
                AllowedUpdates = Array.Empty<UpdateType>()
            };

            string htmlText = $"Hello <u>dear <b>Friend</b></u>\n" +
            "Enjoy this <code>userbot</code> written with <a href=\"https://github.com/wiz0u/WTelegramClient\">WTelegramClient</a>";

            // rateOneToFive(client, htmlText, 1270924322, cts);

            client.StartReceiving(
                updateHandler: HandleUpdateAsync,
                pollingErrorHandler: HandlePollingErrorAsync,
                receiverOptions: recieveOptions,
                cancellationToken: cts);

            var me = await client.GetMeAsync();

            Console.WriteLine($"Start listening for @{me.Username}");
            Console.ReadLine();

        }


        public static async void rateOneToFive(ITelegramBotClient botClient, string htmlText, long chatId, CancellationToken cancellationToken)
        {

            InlineKeyboardMarkup inlineKeyboard = new InlineKeyboardMarkup(new[]
            {
                InlineKeyboardButton.WithCallbackData(text: "1", callbackData: "1"),
                InlineKeyboardButton.WithCallbackData(text: "2", callbackData: "2"),
                InlineKeyboardButton.WithCallbackData(text: "3", callbackData: "3"),
                InlineKeyboardButton.WithCallbackData(text: "4", callbackData: "4"),
                InlineKeyboardButton.WithCallbackData(text: "5", callbackData: "5")
            });

            Message message = await botClient.SendTextMessageAsync(
                chatId: chatId,
                text: htmlText,
                parseMode: ParseMode.Html,
                replyMarkup: inlineKeyboard,
                cancellationToken: cancellationToken);

            Tuple<List<Person>, int> baseInf = await findPersonInBase(file, chatId);
            var people = baseInf.Item1;
            int position = baseInf.Item2;
            people[position].questionsAndAnswers.Add(htmlText, noAnswer);
            writeBase(file, people);
        }
 

        static async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
        {

            long chatId;

            if (update.Type == Telegram.Bot.Types.Enums.UpdateType.CallbackQuery)
            {
                chatId = update.CallbackQuery.From.Id;
                Tuple<List<Person>, int> baseInformation = await findPersonInBase(file, chatId);
                var peopleCall = baseInformation.Item1;
                int positionCall = baseInformation.Item2;

                var keyOfQuestionWithNoAnswer = peopleCall[positionCall].questionsAndAnswers.FirstOrDefault(x => x.Value == noAnswer).Key;

                var answer = update.CallbackQuery.Data.ToString();
                peopleCall[positionCall].questionsAndAnswers[keyOfQuestionWithNoAnswer] = answer;
                writeBase(file, peopleCall);
                return;
            }

            // Only process Message updates: https://core.telegram.org/bots/api#message
            if (!(update.Message is { } inputMessage))
                return;
            // Only process text messages
            if (!(inputMessage.Text is { } messageText))
                return;

            var message = update.Message;
            chatId = message.Chat.Id;



            if (message.Text == "/start")
            {
                Person newPerson = new Person();  // создаём переменную под нового человека
                newPerson.chatId = chatId;

                Message getPhoneNumber = await botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: getPhoneNumberText,
                    cancellationToken: cancellationToken);

                newPerson.questionsAndAnswers = new Dictionary<string, string>();
                newPerson.questionsAndAnswers.Add(getPhoneNumberText, noAnswer);

                newPerson.name = "получить из базы данных ползователей по номеру телефона";

                uploadPerson(newPerson);

                return;
            }

            Tuple<List<Person>, int> baseInf = await findPersonInBase(file, chatId);
            var people = baseInf.Item1;
            int position = baseInf.Item2;

            if (position == people.Count)
            {
                return;
            }

            // добавление номера телефона в базу если необходимо
            addPhoneNumberIfNeeded(people, position, message, botClient, chatId, cancellationToken);
            

            Console.WriteLine($"Received a '{message.Text}' message in chat {chatId}.");   // убрать в конце
                                                                                           //
            Message sentMessage = await botClient.SendTextMessageAsync(
                chatId: chatId,
                text: "You said:\n" + message.Text,
                cancellationToken: cancellationToken);                                     //
        }


        static Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
        {
            var ErrorMessage = exception switch
            {
                ApiRequestException apiRequestException
                    => $"Telegram API Error:\n[{apiRequestException.ErrorCode}]\n{apiRequestException.Message}",
                _ => exception.ToString()
            };

            Console.WriteLine(ErrorMessage);
            return Task.CompletedTask;
        }


        public static async Task<Tuple<List<Person>,int>> findPersonInBase(string file, long chatId)
        {
            var people = await readBase(file);
            int position = 0;
            Person nowWritingPerson = new Person();
            foreach (var i in people)
            {
                if (i.chatId == chatId)
                {
                    // nowWritingPerson = i;
                    break;
                }
                position++;
            }
            return new Tuple<List<Person>, int>(people, position);
        }

        public static async void uploadPerson(Person person)
        {
            var listOfPeople = await readBase(file);
            listOfPeople.Add(person);
            writeBase(file, listOfPeople);
        }

        public static async Task<List<Person>> readBase(string file)
        {
            string json = await System.IO.File.ReadAllTextAsync(file);
            List<Person> people = JsonConvert.DeserializeObject<List<Person>>(json);
            return people;
        }

        public static async void writeBase(string file, List<Person> data)
        {
            string output = JsonConvert.SerializeObject(data, Formatting.Indented);
            await System.IO.File.WriteAllTextAsync(file, output);
        }

        public static async void addPhoneNumberIfNeeded(List<Person> people, int position, Message message, ITelegramBotClient botClient, long chatId, CancellationToken cancellationToken)
        {
            if (people[position].questionsAndAnswers[getPhoneNumberText] == noAnswer)
            {
                if (message.Text[0] == '+' && message.Text.Length == 12)
                {
                    Message rightPhoneNumber = await botClient.SendTextMessageAsync(
                        chatId: chatId,
                        text: authorisationRight,
                        cancellationToken: cancellationToken);

                    people[position].phoneNumber = message.Text;

                    people[position].questionsAndAnswers[getPhoneNumberText] = message.Text;
                    writeBase(file, people);

                }
                else
                {
                    Message wrongPhoneNumber = await botClient.SendTextMessageAsync(
                         chatId: chatId,
                         text: authorisationWrong,
                         cancellationToken: cancellationToken);
                }
            }
        }

    }
}
