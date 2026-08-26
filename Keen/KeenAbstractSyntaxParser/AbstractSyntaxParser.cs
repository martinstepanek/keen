using System;
using System.Collections.Generic;
using System.Linq;
using KeenTokenizer.Tokens;

namespace KeenAbstractSyntaxParser
{
    public class AbstractSyntaxParser
    {
        private readonly List<Token> _tokens;
        private List<Node> _nodes;

        public AbstractSyntaxParser(List<Token> tokens)
        {
            _tokens = tokens;
        }

        public List<Node> GetNodes()
        {
            Parse();
            return _nodes;
        }

        private void Parse()
        {
            _nodes = new List<Node>();
            var rowTokens = GetRowTokens();

            foreach (var rowToken in rowTokens)
            {
                _nodes.Add(GetRowNode(rowToken));
            }
        }

        private List<BracketPair> GetBracketPairs<TOpening, TClosing>(List<Token> tokens)
        {
            var stack = new Stack<BracketPair>();
            var pairs = new List<BracketPair>();

            for (var i = 0; i < tokens.Count; i++)
            {
                if (tokens[i] is TOpening)
                {
                    var bracketPair = new BracketPair {From = i};
                    if (stack.Count > 0)
                    {
                        bracketPair.Parent = stack.Peek();
                    }

                    stack.Push(bracketPair);
                }

                if (tokens[i] is TClosing)
                {
                    var pair = stack.Pop();
                    pair.To = i;
                    pairs.Add(pair);
                }
            }

            return pairs;
        }

        private Node GetRowNode(List<Token> tokens)
        {
            var bracketPairs = GetBracketPairs<OpeningBracket, ClosingBracket>(tokens);
            var squareBracketPairs = GetBracketPairs<OpeningSquareBracket, ClosingSquareBracket>(tokens);
            var node = GetNode(bracketPairs, squareBracketPairs, tokens, 0, tokens.Count - 1);
            return node;
        }

        private Node GetNode(
            List<BracketPair> bracketPairs,
            List<BracketPair> squareBracketPairs,
            List<Token> tokens,
            int from,
            int to
        )
        {
            if (to < from)
            {
                return null;
            }

            var lastIndex = to;
            var lastToken = tokens[lastIndex];

            if (lastToken is ClosingBracket)
            {
                var node = new Node();
                var bracketPair = bracketPairs.Find(pair => pair.To == lastIndex);
                var parent = tokens[bracketPair!.From - 1]; // function name
                var firstChildIndex = bracketPair.From - 3;
                var firstChild = tokens[firstChildIndex]; // function name, dot and variable name
                Node childNode = null;

                node.Value = parent;

                if (firstChild is ClosingBracket || firstChild is ClosingSquareBracket)
                {
                    var innerFrom = bracketPair.Parent?.From + 1 ?? 0;
                    childNode = GetNode(bracketPairs, squareBracketPairs, tokens, innerFrom, firstChildIndex);
                    if (childNode != null)
                    {
                        node.Children.Add(childNode);
                    }
                }
                else
                {
                    node.Children.Add(new Node {Value = firstChild});
                }

                childNode = GetNode(bracketPairs, squareBracketPairs, tokens, bracketPair.From + 1, bracketPair.To - 1);
                if (childNode != null)
                {
                    node.Children.Add(childNode);
                }

                return node;
            }

            if (lastToken is ClosingSquareBracket)
            {
                var node = new Node();
                var bracketPair = squareBracketPairs.Find(pair => pair.To == lastIndex);
                node.Value = tokens[bracketPair!.To];
                var nodes = GetNodesSeparatedByComma(bracketPairs, squareBracketPairs, tokens, bracketPair!.From + 1,
                    bracketPair.To - 1);
                node.Children = nodes;
                return node;
            }

            if (lastToken is Word || lastToken is Number || lastToken is QuotedContent)
            {
                return new Node {Value = lastToken};
            }

            throw new Exception("Unexpected token: " + lastToken.GetType());
        }

        private List<Node> GetNodesSeparatedByComma(
            List<BracketPair> bracketPairs,
            List<BracketPair> squareBracketPairs,
            List<Token> tokens,
            int from,
            int to
        )
        {
            var nodes = new List<Node>();
            int innerFrom = from;
            for (int i = from; i <= to; i++)
            {
                if (tokens[i] is Comma)
                {
                    nodes.Add(GetNode(bracketPairs, squareBracketPairs, tokens, innerFrom, i - 1));
                }

                if (tokens[i] is OpeningSquareBracket)
                {
                    var bracketPair = squareBracketPairs.Find(pair => pair.From == i);
                    var node = GetNode(bracketPairs, squareBracketPairs, tokens, bracketPair!.From, bracketPair.To);
                    nodes.Add(node);
                    i = bracketPair.To;
                }
            }

            var lastNode = GetNode(bracketPairs, squareBracketPairs, tokens, innerFrom, to);
            if (lastNode != null)
            {
                nodes.Add(lastNode);
            }

            return nodes;
        }

        private IEnumerable<List<Token>> GetRowTokens()
        {
            var rowTokens = new List<List<Token>>();
            var currentRowToken = new List<Token>();

            foreach (var token in _tokens)
            {
                if (token is Semicolon)
                {
                    rowTokens.Add(currentRowToken);
                    currentRowToken = new List<Token>();
                }
                else
                {
                    currentRowToken.Add(token);
                }
            }

            return rowTokens;
        }
    }
}