using System;
using System.Collections.Generic;
using System.Text;

namespace ianco99.ToolBox.Blueprints
{
    public sealed class BlueprintData
    {
        private const char SEPARATOR = ',';
        private const char QUOTE = '"';
        private const char NEW_LINE = '\n';
        private const char CARRIAGE_RETURN = '\r';

        private readonly string tableName;
        private readonly List<string> blueprintIDs;
        private readonly List<string> parameters;
        private readonly Dictionary<string, Dictionary<string, string>> valueByParameterByBlueprintID;

        public string TableName => tableName;
        public List<string> BlueprintIDs => blueprintIDs;
        public List<string> Parameters => parameters;

        public BlueprintData(string tableName, string csvContent)
        {
            this.tableName = tableName;
            blueprintIDs = new List<string>();
            parameters = new List<string>();
            valueByParameterByBlueprintID = new Dictionary<string, Dictionary<string, string>>();

            List<List<string>> rows = ParseRows(csvContent);

            if (rows.Count == 0)
                throw new DataMisalignedException($"Blueprint table {tableName} is empty");

            List<string> header = rows[0];

            for (int column = 1; column < header.Count; column++)
            {
                parameters.Add(header[column]);
            }

            for (int row = 1; row < rows.Count; row++)
            {
                List<string> cells = rows[row];

                if (cells.Count == 0 || string.IsNullOrEmpty(cells[0]))
                    continue;

                string blueprintID = cells[0];

                if (valueByParameterByBlueprintID.ContainsKey(blueprintID))
                    throw new DataMisalignedException($"Blueprint table {tableName} repeats id {blueprintID} at row {row + 1}");

                Dictionary<string, string> valueByParameter = new Dictionary<string, string>();

                for (int column = 1; column < header.Count; column++)
                {
                    string value = column < cells.Count ? cells[column] : string.Empty;
                    valueByParameter.Add(header[column], value);
                }

                blueprintIDs.Add(blueprintID);
                valueByParameterByBlueprintID.Add(blueprintID, valueByParameter);
            }
        }

        public bool Contains(string blueprintID) => valueByParameterByBlueprintID.ContainsKey(blueprintID);

        public string this[string blueprintID, string parameter]
        {
            get
            {
                if (!valueByParameterByBlueprintID.TryGetValue(blueprintID, out Dictionary<string, string> valueByParameter))
                    throw new MissingFieldException($"Blueprint table {tableName} has no id {blueprintID}");

                if (!valueByParameter.TryGetValue(parameter, out string value))
                    throw new MissingFieldException($"Blueprint table {tableName} has no column {parameter}");

                return value;
            }
        }

        private static List<List<string>> ParseRows(string csvContent)
        {
            List<List<string>> rows = new List<List<string>>();
            List<string> currentRow = new List<string>();
            StringBuilder currentCell = new StringBuilder();
            bool isInsideQuotes = false;

            for (int i = 0; i < csvContent.Length; i++)
            {
                char character = csvContent[i];

                if (isInsideQuotes)
                {
                    if (character != QUOTE)
                    {
                        currentCell.Append(character);
                        continue;
                    }

                    bool isEscapedQuote = i + 1 < csvContent.Length && csvContent[i + 1] == QUOTE;

                    if (isEscapedQuote)
                    {
                        currentCell.Append(QUOTE);
                        i++;
                    }
                    else
                    {
                        isInsideQuotes = false;
                    }

                    continue;
                }

                if (character == QUOTE)
                {
                    isInsideQuotes = true;
                }
                else if (character == SEPARATOR)
                {
                    currentRow.Add(currentCell.ToString().Trim());
                    currentCell.Clear();
                }
                else if (character == NEW_LINE)
                {
                    currentRow.Add(currentCell.ToString().Trim());
                    currentCell.Clear();
                    rows.Add(currentRow);
                    currentRow = new List<string>();
                }
                else if (character != CARRIAGE_RETURN)
                {
                    currentCell.Append(character);
                }
            }

            if (currentCell.Length > 0 || currentRow.Count > 0)
            {
                currentRow.Add(currentCell.ToString().Trim());
                rows.Add(currentRow);
            }

            return rows;
        }
    }
}
