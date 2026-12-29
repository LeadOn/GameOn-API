// <copyright file="OpggMcpNotationParser.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Text;
    using Newtonsoft.Json.Linq;

    /// <summary>
    /// Parses the payload text returned by OP.GG's MCP endpoint (<c>https://mcp-api.op.gg/mcp</c>).
    /// Responses arrive either as plain JSON or in OP.GG's compact class-constructor notation
    /// (<c>class Foo: a,b</c> header lines followed by <c>Foo(1,"x")</c>). Both convert to a standard
    /// <see cref="JToken"/> tree so callers read normal property names regardless of dynamic variant names
    /// (<c>RankEntrie</c>, <c>RankEntrie1</c>, <c>RankEntrie2</c>…).
    /// </summary>
    public static class OpggMcpNotationParser
    {
        /// <summary>
        /// Parses an OP.GG MCP text payload into a <see cref="JToken"/>.
        /// </summary>
        /// <param name="text">Raw text from <c>result.content[0].text</c>.</param>
        /// <returns>The parsed token, or null when empty or unreadable.</returns>
        public static JToken? Parse(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            var trimmed = text.Trim();
            if (trimmed[0] is '{' or '[')
            {
                return JToken.Parse(trimmed);
            }

            var schemas = new Dictionary<string, string[]>(StringComparer.Ordinal);
            var pos = 0;

            while (pos < trimmed.Length)
            {
                var lineEnd = trimmed.IndexOf('\n', pos);
                var line = (lineEnd < 0 ? trimmed[pos..] : trimmed[pos..lineEnd]).Trim();

                if (line.Length == 0)
                {
                    if (lineEnd < 0)
                    {
                        return null;
                    }

                    pos = lineEnd + 1;
                    continue;
                }

                if (line.StartsWith("class ", StringComparison.Ordinal))
                {
                    var colon = line.IndexOf(':', StringComparison.Ordinal);
                    if (colon > 6)
                    {
                        var typeName = line[6..colon].Trim();
                        var fields = line[(colon + 1)..]
                            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                        schemas[typeName] = fields;
                    }

                    if (lineEnd < 0)
                    {
                        return null;
                    }

                    pos = lineEnd + 1;
                    continue;
                }

                // First non-header line starts the value expression.
                var parser = new Reader(trimmed, pos, schemas);
                return parser.ReadValue();
            }

            return null;
        }

        private ref struct Reader
        {
            private readonly string input;
            private readonly Dictionary<string, string[]> schemas;
            private int pos;

            public Reader(string input, int start, Dictionary<string, string[]> schemas)
            {
                this.input = input;
                this.pos = start;
                this.schemas = schemas;
            }

            public JToken ReadValue()
            {
                this.SkipWhitespace();
                if (this.pos >= this.input.Length)
                {
                    return JValue.CreateNull();
                }

                var ch = this.input[this.pos];
                if (ch == '"')
                {
                    return new JValue(this.ReadString());
                }

                if (ch == '[')
                {
                    return this.ReadArray();
                }

                if (ch == '-' || char.IsDigit(ch))
                {
                    return this.ReadNumber();
                }

                var ident = this.ReadIdentifier();
                this.SkipWhitespace();

                if (this.pos < this.input.Length && this.input[this.pos] == '(')
                {
                    return this.ReadObject(ident);
                }

                return ident switch
                {
                    "null" => JValue.CreateNull(),
                    "true" => new JValue(true),
                    "false" => new JValue(false),
                    _ => new JValue(ident),
                };
            }

            private JObject ReadObject(string typeName)
            {
                // Consume '('
                this.pos++;
                var args = new List<JToken>();
                this.SkipWhitespace();

                if (this.pos < this.input.Length && this.input[this.pos] == ')')
                {
                    this.pos++;
                }
                else
                {
                    while (this.pos < this.input.Length)
                    {
                        args.Add(this.ReadValue());
                        this.SkipWhitespace();

                        if (this.pos >= this.input.Length)
                        {
                            break;
                        }

                        if (this.input[this.pos] == ',')
                        {
                            this.pos++;
                            continue;
                        }

                        if (this.input[this.pos] == ')')
                        {
                            this.pos++;
                            break;
                        }

                        throw new FormatException($"Unexpected character '{this.input[this.pos]}' at position {this.pos} while reading {typeName}.");
                    }
                }

                var obj = new JObject();
                if (this.schemas.TryGetValue(typeName, out var fields))
                {
                    for (var i = 0; i < args.Count; i++)
                    {
                        var key = i < fields.Length ? fields[i] : $"_{i}";
                        obj[key] = args[i];
                    }
                }
                else
                {
                    for (var i = 0; i < args.Count; i++)
                    {
                        obj[$"_{i}"] = args[i];
                    }
                }

                return obj;
            }

            private JArray ReadArray()
            {
                // Consume '['
                this.pos++;
                var arr = new JArray();
                this.SkipWhitespace();

                if (this.pos < this.input.Length && this.input[this.pos] == ']')
                {
                    this.pos++;
                    return arr;
                }

                while (this.pos < this.input.Length)
                {
                    arr.Add(this.ReadValue());
                    this.SkipWhitespace();

                    if (this.pos >= this.input.Length)
                    {
                        break;
                    }

                    if (this.input[this.pos] == ',')
                    {
                        this.pos++;
                        continue;
                    }

                    if (this.input[this.pos] == ']')
                    {
                        this.pos++;
                        break;
                    }

                    throw new FormatException($"Unexpected character '{this.input[this.pos]}' at position {this.pos} while reading array.");
                }

                return arr;
            }

            private string ReadString()
            {
                // Consume opening '"'
                this.pos++;
                var sb = new StringBuilder();

                while (this.pos < this.input.Length)
                {
                    var ch = this.input[this.pos++];
                    if (ch == '"')
                    {
                        return sb.ToString();
                    }

                    if (ch == '\\' && this.pos < this.input.Length)
                    {
                        var escaped = this.input[this.pos++];
                        switch (escaped)
                        {
                            case '"':
                                sb.Append('"');
                                break;
                            case '\\':
                                sb.Append('\\');
                                break;
                            case '/':
                                sb.Append('/');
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
                            case 'u' when this.pos + 4 <= this.input.Length:
                                var hex = this.input.Substring(this.pos, 4);
                                if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var codePoint))
                                {
                                    sb.Append((char)codePoint);
                                    this.pos += 4;
                                }

                                break;
                            default:
                                sb.Append(escaped);
                                break;
                        }
                    }
                    else
                    {
                        sb.Append(ch);
                    }
                }

                throw new FormatException("Unterminated string literal in OP.GG MCP response.");
            }

            private JValue ReadNumber()
            {
                var start = this.pos;
                if (this.input[this.pos] == '-')
                {
                    this.pos++;
                }

                var isFloat = false;
                while (this.pos < this.input.Length)
                {
                    var ch = this.input[this.pos];
                    if (char.IsDigit(ch))
                    {
                        this.pos++;
                    }
                    else if (ch is '.' or 'e' or 'E' or '+' or '-')
                    {
                        isFloat = true;
                        this.pos++;
                    }
                    else
                    {
                        break;
                    }
                }

                var raw = this.input[start..this.pos];
                if (!isFloat && long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var intVal))
                {
                    return new JValue(intVal);
                }

                if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var dblVal))
                {
                    return new JValue(dblVal);
                }

                return new JValue(raw);
            }

            private string ReadIdentifier()
            {
                var start = this.pos;
                while (this.pos < this.input.Length && (char.IsLetterOrDigit(this.input[this.pos]) || this.input[this.pos] == '_'))
                {
                    this.pos++;
                }

                return this.input[start..this.pos];
            }

            private void SkipWhitespace()
            {
                while (this.pos < this.input.Length && char.IsWhiteSpace(this.input[this.pos]))
                {
                    this.pos++;
                }
            }
        }
    }
}
