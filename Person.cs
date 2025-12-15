using System;
using System.Collections.Generic;
using System.Text;

namespace BotTelegram
{
    class Person
    {
        public string name { get; set; }

        public string phoneNumber { get; set; }

        public long chatId { get; set; }

        public Dictionary<string, string> questionsAndAnswers { get; set; }

        public string lastQuestion { get; set; }

    }
}
