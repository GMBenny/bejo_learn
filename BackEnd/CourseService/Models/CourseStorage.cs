namespace CourseService.Models
{
    public class CourseStorage
    {
        public string ID => $"{CourseID}_{Version}";  // Like: FotoTeknikMellem_2
        
        public string PartitionKey { get; set; } // Like: DAN, ENG, GER, SVE...

        public string CourseGroup { get; set; } // Like Foto, Programming, IT, Language ect
        public string CourseID { get; set; } // Like: FotoTeknikMellem
        public int Version { get; set; } // like: 2

        public string OwnerID { get; set; } // Like: 1234
        public string ApprovedByID { get; set; } // Like: abcd
        public string CommentsOnNotApproved { get; set; } // Like: "Please change...."

        public string[] RequiredCoursesIDs { get; set; } // Like [FotoTeknikIntro]

        public bool Active { get; set; } // True

        public string Headline { get; set; } // Like: Introduktion til foto teknik
        public string Description { get; set; } // Her lærer du om lukkertid, blænder og ISO

        public Page[] Pages { get; set; } // Sider med information, som sider i en bog


        public class Page
        {
            public int PageNumber { get; set; } // 1
            public string Headline { get; set; } // Intro til kamera, Stille skarp, Lukkertid, Blænde, ISO, komposition

            public Section[] Sections { get; set; }


            public class Section
            {
                public int SectionNumber { get; set; } // 1

                public string SectionHeadline { get; set; }

                public TextWithImage TextWithImages { get; set; } // En sektion kan bestå af et tekstfelt med evt billede
                public TextWithImage[] Slider { get; set; } // Der kan være flere tekstfelter med tilhørende billede i en sektion, som brugeren kan bladre igennem - f.x. f/2.0 og billede, f/8.0 og billede og f/22 og billede
                public ShowHideTextWithImage ShowHide { get; set; } // Der kan være en sektion med en overskrift, som brugeren kan klikke på for at se teksten og evt billede

                public Question[] Questions { get; set; }  // Der kan være spørgsmål for at sikre at brugeren forstod siden

                public class ShowHideTextWithImage
                {
                    public string Headline { get; set; }
                    public bool DefaultShown { get; set; }
                    public string Text { get; set; } // Tekst i en given sektion
                    public string ImgSrc { get; set; } // Sti til evt billede
                }
                public class TextWithImage
                {
                    public string Text { get; set; } // Tekst i en given sektion
                    public string ImgSrc { get; set; } // Sti til evt billede
                }
                public class Question
                {
                    public int QuestionNumber { get; set; }
                    public string Text { get; set; } // Selve spørgsmålet. F/16 har større åbning end F/2?
                    public string ImgSrc { get; set; } // Evt billede til spørgsmålet
                    public Answer[] Answers { get; set; } // Svarmulighederne

                    public class Answer
                    {
                        public string AnswerNumber { get; set; } // f.x. 1
                        public string AnswerText { get; set; } // En forkert svarmulighed: Ja. Eftersom 16 er et større tal end 2 betyder det at det er en stor åbning
                        public bool IsCorrect { get; set; } // False
                        public string Feedback { get; set; } // F/16 ved en brændvide på 24mm giver en åbning på 24/16=1,5mm hvilket er et lille hul
                    }
                }
            }
        }
    }
}