using System;
using System.Collections.Generic;

namespace SimpleLanguage
{
    enum TokenType
    {
        Number, Identifier, Keyword, LParen, RParen, LBrace, RBrace,
        Semicolon, Assign, LessThan, Decrement, EndOfFile
    }

    class Token
    {
        public TokenType Type { get; set; }
        public string Value { get; set; }
    }

    class Lexer
    {
        private string _source;
        private int _position;

        public Lexer(string source)
        {
            _source = source;
            _position = 0;
        }

        public List<Token> Tokenize()
        {
            var tokens = new List<Token>();
            Token token;
            while ((token = GetNextToken()).Type != TokenType.EndOfFile)
                tokens.Add(token);
            return tokens;
        }

        private char Current => _position < _source.Length ? _source[_position] : '\0';
        private char Peek => _position + 1 < _source.Length ? _source[_position + 1] : '\0';

        private Token GetNextToken()
        {
            SkipWhitespace();
            if (_position >= _source.Length)
                return new Token { Type = TokenType.EndOfFile, Value = "" };

            if (char.IsDigit(Current))
                return ReadNumber();
            if (char.IsLetter(Current))
                return ReadIdentifier();

            switch (Current)
            {
                case '(': _position++; return CreateToken(TokenType.LParen, "(");
                case ')': _position++; return CreateToken(TokenType.RParen, ")");
                case '{': _position++; return CreateToken(TokenType.LBrace, "{");
                case '}': _position++; return CreateToken(TokenType.RBrace, "}");
                case ';': _position++; return CreateToken(TokenType.Semicolon, ";");
                case '=': _position++; return CreateToken(TokenType.Assign, "=");
                case '<': _position++; return CreateToken(TokenType.LessThan, "<");
                case '-':
                    if (Peek == '-')
                    {
                        _position += 2;
                        return CreateToken(TokenType.Decrement, "--");
                    }
                    throw new Exception($"Неожиданный символ '-'");
                default:
                    throw new Exception($"Неизвестный символ '{Current}'");
            }
        }

        private void SkipWhitespace()
        {
            while (_position < _source.Length && char.IsWhiteSpace(Current))
                _position++;
        }

        private Token ReadNumber()
        {
            string number = "";
            while (_position < _source.Length && char.IsDigit(Current))
            {
                number += Current;
                _position++;
            }
            return CreateToken(TokenType.Number, number);
        }

        private Token ReadIdentifier()
        {
            string identifier = "";
            while (_position < _source.Length && (char.IsLetterOrDigit(Current) || Current == '_' || Current == '.'))
            {
                identifier += Current;
                _position++;
            }

            TokenType type = TokenType.Identifier;
            if (identifier == "int" || identifier == "while" || identifier == "input" || identifier == "Console.WriteLine")
                type = TokenType.Keyword;

            return CreateToken(type, identifier);
        }

        private Token CreateToken(TokenType type, string value)
        {
            return new Token { Type = type, Value = value };
        }
    }

    class Interpreter
    {
        private Dictionary<string, int> _variables = new Dictionary<string, int>();
        private List<Token> _tokens;
        private int _position;

        public void Execute(string code)
        {
            var lexer = new Lexer(code);
            _tokens = lexer.Tokenize();
            _position = 0;

            while (_position < _tokens.Count)
                ParseStatement();
        }

        private Token Current => _position < _tokens.Count ? _tokens[_position] : null;

        private void ParseStatement()
        {
            if (Current.Type == TokenType.Keyword)
            {
                switch (Current.Value)
                {
                    case "int": ParseDeclaration(); break;
                    case "while": ParseWhile(); break;
                    case "Console.WriteLine": ParsePrint(); break;
                    default: throw new Exception($"Неизвестное ключевое слово {Current.Value}");
                }
            }
            else if (Current.Type == TokenType.Identifier)
            {
                ParseAssignment();
            }
            else
            {
                throw new Exception($"Неожиданный токен {Current.Value}");
            }
        }

        private void ParseDeclaration()
        {
            Match(TokenType.Keyword, "int");
            string varName = Current.Value;
            Match(TokenType.Identifier, null);
            Match(TokenType.Assign, "=");

            int value;
            if (Current.Type == TokenType.Keyword && Current.Value == "input")
            {
                value = GetInput();
            }
            else
            {
                value = ParseExpression();
            }

            Match(TokenType.Semicolon, ";");
            _variables[varName] = value;
        }

        private int GetInput()
        {
            Match(TokenType.Keyword, "input");
            Match(TokenType.LParen, "(");
            Match(TokenType.RParen, ")");

            Console.Write("Введите число: ");
            string input = Console.ReadLine();
            return int.Parse(input);
        }

        private void ParseAssignment()
        {
            string varName = Current.Value;
            Match(TokenType.Identifier, null);

            if (Current.Type == TokenType.Decrement)
            {
                Match(TokenType.Decrement, "--");
                Match(TokenType.Semicolon, ";");
                if (_variables.ContainsKey(varName))
                    _variables[varName]--;
                else
                    throw new Exception($"Переменная {varName} не определена");
            }
            else if (Current.Type == TokenType.Assign)
            {
                Match(TokenType.Assign, "=");
                int value = ParseExpression();
                Match(TokenType.Semicolon, ";");
                _variables[varName] = value;
            }
            else
            {
                throw new Exception($"Неожиданный токен {Current.Value}");
            }
        }

        private void ParseWhile()
        {
            Match(TokenType.Keyword, "while");
            Match(TokenType.LParen, "(");

            string leftVar = Current.Value;
            Match(TokenType.Identifier, null);
            Match(TokenType.LessThan, "<");
            string rightVar = Current.Value;
            Match(TokenType.Identifier, null);
            Match(TokenType.RParen, ")");
            Match(TokenType.LBrace, "{");

            int loopStart = _position;

            while (_variables[leftVar] < _variables[rightVar])
            {
                _position = loopStart;
                while (_position < _tokens.Count && Current.Type != TokenType.RBrace)
                {
                    ParseStatement();
                }
            }

            Match(TokenType.RBrace, "}");
        }

        private void ParsePrint()
        {
            Match(TokenType.Keyword, "Console.WriteLine");
            Match(TokenType.LParen, "(");

            string varName = Current.Value;
            Match(TokenType.Identifier, null);

            if (_variables.ContainsKey(varName))
                Console.WriteLine(_variables[varName]);
            else
                throw new Exception($"Переменная {varName} не определена");

            Match(TokenType.RParen, ")");
            Match(TokenType.Semicolon, ";");
        }

        private int ParseExpression()
        {
            if (Current.Type == TokenType.Number)
            {
                int value = int.Parse(Current.Value);
                _position++;
                return value;
            }
            else if (Current.Type == TokenType.Identifier)
            {
                string varName = Current.Value;
                _position++;
                if (_variables.ContainsKey(varName))
                    return _variables[varName];
                else
                    throw new Exception($"Переменная {varName} не определена");
            }

            throw new Exception("Ожидалось число или переменная");
        }

        private void Match(TokenType expectedType, string expectedValue)
        {
            if (Current == null)
                throw new Exception("Неожиданный конец файла");

            if (Current.Type != expectedType)
                throw new Exception($"Ожидался {expectedType}, получен {Current.Type}");

            if (expectedValue != null && Current.Value != expectedValue)
                throw new Exception($"Ожидалось {expectedValue}, получено {Current.Value}");

            _position++;
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            string program = @"
int n = input();
int i = 0;
while(i < n)
{
    Console.WriteLine(n);
    n--;
}";
            Console.WriteLine("Исходная программа:");
            Console.WriteLine(program);
            Console.WriteLine("\nВвод данных:\n");

            var interpreter = new Interpreter();

            try
            {
                interpreter.Execute(program);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nОшибка: {ex.Message}");
            }
        }
    }
}