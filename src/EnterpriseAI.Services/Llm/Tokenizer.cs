using System;
using System.Collections.Generic;
using System.Linq;

namespace EnterpriseAI.Services.Llm
{
    public static class Tokenizer
    {
        private static readonly HashSet<string> Stop = new HashSet<string>
        {
            "the","and","for","are","with","that","this","from","what","which","who","how","can","does","have","has",
            "was","were","will","you","your","our","any","all","about","into","than","then","them","their","there",
            "show","tell","give","please","me","my","a","an","of","to","in","on","is","it","be","as","by","at","or"
        };

        public static List<string> Tokenize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return new List<string>();
            var chars = text.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray();
            return new string(chars)
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(t => t.Length > 1 && !Stop.Contains(t))
                .ToList();
        }
    }
}
