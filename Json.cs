using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace RuptureProduction
{
    // Stolen from https://github.com/gering/Tiny-JSON

    public class JsonParser : IDisposable
    {

        private enum Token { None, CurlyOpen, CurlyClose, SquareOpen, SquareClose, Colon, Comma, String, Number, BoolOrNull };

        private StringReader json;
        private StringBuilder sb;

        /// <summary>
        /// Parses a json formatted string
        /// </summary>
        /// <param name="jsonString"></param>
        /// <returns></returns>
        // Returns an object.
        // While it is a variable of type 'object', the actual type will be one of:
        // String = a single string
        // Double = a floating point number
        // Int64 = an integer
        // bool = either "true" or "false"
        // null = null
        // Dictionary<string, object> = a json key/value list.
        // List<object> = a list containing the values in a json array.
        // For the Dictionary and List, the value objects are also one of the types in this list.
        public static object ParseValue(string jsonString)
        {
            using (var parser = new JsonParser(jsonString))
            {
                return parser.ParseValue();
            }
        }

        private JsonParser()
        {
            sb = new StringBuilder();
        }

        private JsonParser(string jsonString) : this()
        {
            json = new StringReader(jsonString);
        }

        //** Reading Token **//

        private bool EndReached()
        {
            return (json.Peek() == -1);
        }

        private bool PeekWordbreak()
        {
            char c = PeekChar();
            return (c == ' ' || c == ',' || c == ':' || c == '\"' || c == '{' || c == '}' || c == '[' || c == ']' || c == '\t' || c == '\n' || c == '\r');
        }

        private bool PeekWhitespace()
        {
            char c = PeekChar();
            return (c == ' ' || c == '\t' || c == '\n' || c == '\r');
        }

        private bool PeekEol()
        {
            char c = PeekChar();
            return (c == '\n' || c == '\r');
        }

        private char PeekChar()
        {
            return Convert.ToChar(json.Peek());
        }

        private char ReadChar()
        {
            return Convert.ToChar(json.Read());
        }

        private string ReadWord()
        {
            sb.Clear();
            while (!PeekWordbreak() && !EndReached())
            {
                sb.Append(ReadChar());
            }
            return (EndReached() ? null : sb.ToString());
        }

        private void EatWhitespace()
        {
            while (PeekWhitespace())
            {
                json.Read();
            }
        }

        private void EatLine()
        {
            while (!EndReached() && !PeekEol())
            {
                json.Read();
            }
        }

        private void EatBlockComment()
        {
            while (!EndReached())
            {
                json.Read();
                if (PeekChar() == '*')
                {
                    json.Read(); // eat the *, look for /
                    if (PeekChar() == '/')
                    {
                        json.Read(); // eat the /
                                     // go peek next token
                        return;
                    }
                }
            }
        }

        private Token PeekToken()
        {
            while (true)
            {
                EatWhitespace();
                if (EndReached())
                {
                    return Token.None;
                }
                switch (PeekChar())
                {
                    case '{':
                        return Token.CurlyOpen;
                    case '}':
                        return Token.CurlyClose;
                    case '[':
                        return Token.SquareOpen;
                    case ']':
                        return Token.SquareClose;
                    case ',':
                        return Token.Comma;
                    case '"':
                        return Token.String;
                    case ':':
                        return Token.Colon;
                    case '0':
                    case '1':
                    case '2':
                    case '3':
                    case '4':
                    case '5':
                    case '6':
                    case '7':
                    case '8':
                    case '9':
                    case '-':
                        return Token.Number;
                    case 't':
                    case 'f':
                    case 'n':
                        return Token.BoolOrNull;
                    case '/': // comment - skip ahead to end of line
                        json.Read(); // eat the /
                        if (PeekChar() == '/')
                        {
                            //  "//" comment - skip ahead to end of line
                            EatLine();
                            // go peek next token
                            continue;
                        }
                        else if (PeekChar() == '*')
                        {
                            EatBlockComment();
                            continue;
                        }
                        return Token.None;
                    default:
                        return Token.None;
                }
            }
        }

        //** Parsing Parts **//

        private object ParseBoolOrNull()
        {
            if (PeekToken() == Token.BoolOrNull)
            {
                string boolValue = ReadWord();
                if (boolValue == "true")
                {
                    return true;
                }
                if (boolValue == "false")
                {
                    return false;
                }
                if (boolValue == "null")
                {
                    return null;
                }
                throw new FormatException("Unexpected bool value: " + boolValue);
            }
            throw new FormatException("Unexpected bool token: " + PeekToken());
        }

        private object ParseNumber()
        {
            if (PeekToken() == Token.Number)
            {
                string number = ReadWord();
                if (number.Contains("."))
                {
                    double parsed;
                    if (Double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                    {
                        return parsed;
                    }
                }
                else
                {
                    long parsed;
                    if (Int64.TryParse(number, out parsed))
                    {
                        return parsed;
                    }
                }
                throw new FormatException("Unexpected number value: " + number);
            }
            throw new FormatException("Unexpected number token: " + PeekToken());
        }

        private string ParseString()
        {
            if (PeekToken() == Token.String)
            {
                ReadChar(); // ditch opening quote

                sb.Clear();
                char c;
                while (true)
                {
                    if (EndReached())
                    {
                        return null;
                    }

                    c = ReadChar();
                    switch (c)
                    {
                        case '"':
                            return sb.ToString();
                        case '\\':
                            if (EndReached())
                            {
                                return null;
                            }

                            c = ReadChar();
                            switch (c)
                            {
                                case '"':
                                case '\\':
                                case '/':
                                    sb.Append(c);
                                    break;
                                case 'b':
                                    sb.Append('\b');
                                    break;
                                case 'f':
                                    sb.Append('\f');
                                    break;
                                case 'n':
                                    sb.Append('\n');
                                    break;
                                case 'r':
                                    sb.Append('\r');
                                    break;
                                case 't':
                                    sb.Append('\t');
                                    break;
                                case 'u':
                                    var hex = String.Concat(ReadChar(), ReadChar(), ReadChar(), ReadChar());
                                    sb.Append((char)Convert.ToInt32(hex, 16));
                                    break;
                            }
                            break;
                        default:
                            sb.Append(c);
                            break;
                    }
                }
            }
            throw new FormatException("Unexpected string token: " + PeekToken());
        }

        //** Parsing Objects **//

        private Dictionary<string, object> ParseObject()
        {
            if (PeekToken() == Token.CurlyOpen)
            {
                json.Read(); // ditch opening brace

                Dictionary<string, object> table = new Dictionary<string, object>();

                while (true)
                {
                    switch (PeekToken())
                    {
                        case Token.None:
                            return null;
                        case Token.Comma:
                            json.Read();
                            continue;
                        case Token.CurlyClose:
                            json.Read();
                            return table;
                        default:
                            string name = ParseString();
                            if (string.IsNullOrEmpty(name))
                            {
                                return null;
                            }

                            if (PeekToken() != Token.Colon)
                            {
                                return null;
                            }
                            json.Read(); // ditch the colon

                            table[name] = ParseValue();
                            break;
                    }
                }
            }
            throw new FormatException("Unexpected object token: " + PeekToken());
        }

        private List<object> ParseArray()
        {
            if (PeekToken() == Token.SquareOpen)
            {
                json.Read(); // ditch opening brace

                List<object> array = new List<object>();

                while (true)
                {
                    switch (PeekToken())
                    {
                        case Token.None:
                            return null;
                        case Token.Comma:
                            json.Read();
                            continue;
                        case Token.SquareClose:
                            json.Read();
                            return array;
                        default:
                            array.Add(ParseValue());
                            break;
                    }
                }
            }
            throw new FormatException("Unexpected array token: " + PeekToken());
        }

        private object ParseValue()
        {
            switch (PeekToken())
            {
                case Token.String:
                    return ParseString();
                case Token.Number:
                    return ParseNumber();
                case Token.BoolOrNull:
                    return ParseBoolOrNull();
                case Token.CurlyOpen:
                    return ParseObject();
                case Token.SquareOpen:
                    return ParseArray();
            }
            throw new FormatException("Unexpected value token: " + PeekToken());
        }

        #region IDisposable Members
        /// <summary>
        /// Indicates if Dispose() has already been called.
        /// </summary>
        private bool disposed;  // initial value = false

        /// <summary>
        /// Dispose managed and unmanaged resources
        /// </summary>
        /// <param name="disposing">TRUE: Dispose managed and unmanaged resources
        /// FALSE: Dispose unmanaged resources only</param>
        protected virtual void Dispose(bool disposing)
        {
            // If this has already been called, return immediately
            if (disposed)
            {
                return;
            }

            // if disposing is true, dispose was called from
            // code, so dispose managed resources.
            // if false, it was called by the runtime,
            // so just dispose the unmanaged stuff, if any.
            json?.Dispose();
            json = null;
            sb?.Clear();
            sb = null;

            // dispose any unmanaged resources here

            // set flag so we don't call this again.
            disposed = true;
        }

        /// <summary>
        /// Dispose respources
        /// </summary>
        public void Dispose()
        {
            // Dispose resources
            Dispose(true);
        }
        #endregion
    }
}