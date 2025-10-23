using System.Collections.Generic;
using System.Linq;

namespace HumHum.Backend.DataModels
{
    public class GrubtechBranchProductAddon : DatabaseDocument
    {
        public string ModifierGroupId { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public int? MaxPermitted { get; set; }

        public int? MinPermitted { get; set; }

        public List<GrubtechBranchProductAddonChoice> ProductAddonChoices { get; set; }

        public List<string> Tags { get; set; }

        public ProductAddonType GetProductAddonType()
        {
            ProductAddonType addonType;

            if (ProductAddonChoices?.Count == 1)
            {
                if (MaxPermitted == 1)
                {
                    addonType = ProductAddonType.SingleChoice;
                }
                else
                {
                    addonType = ProductAddonType.Numeric;
                }
            }
            else
            {
                if (MaxPermitted > 1 && MaxPermitted == ProductAddonChoices?.Count)
                {
                    addonType = ProductAddonType.MultipleChoices;
                }
                else
                {
                    addonType = ProductAddonType.SingleMultipleChoice;
                }
            }

            /*            if (MaxPermitted == 1 && ProductAddonChoices?.Count == 1)
                        {
                            addonType = ProductAddonType.SingleChoice;
                        }
                        else if (MaxPermitted == 1 && ProductAddonChoices?.Count > 1)
                        {
                            addonType = ProductAddonType.SingleMultipleChoice;
                        }
                        else if (MaxPermitted > 1 && MaxPermitted == ProductAddonChoices?.Count)
                        {
                            addonType = ProductAddonType.MultipleChoices;
                        }
                        else
                        {
                            addonType = ProductAddonType.Numeric;
                        }*/

            return addonType;
        }

        public bool IsAvailable(ProductAddonType addonType)
        {
            bool isAvailable;

            switch (addonType)
            {
                case ProductAddonType.SingleChoice:
                case ProductAddonType.Numeric:
                    isAvailable = ProductAddonChoices?.FirstOrDefault()?.IsAvailable ?? true;
                    break;
                default:
                    isAvailable = true;
                    break;
            }

            return isAvailable;
        }

        public string GetArabicName(ProductAddonType addonType)
        {
            string arabicName;

            switch (addonType)
            {
                case ProductAddonType.SingleChoice:
                case ProductAddonType.Numeric:
                    arabicName = $"{ArabicName} - {ProductAddonChoices?.FirstOrDefault()?.ArabicName}";
                    break;
                default:
                    arabicName = ArabicName;
                    break;
            }

            return arabicName;
        }

        public string GetEnglishName(ProductAddonType addonType)
        {
            string englishName;

            switch (addonType)
            {
                case ProductAddonType.SingleChoice:
                case ProductAddonType.Numeric:
                    englishName = $"{EnglishName} - {ProductAddonChoices?.FirstOrDefault()?.EnglishName}";
                    break;
                default:
                    englishName = EnglishName;
                    break;
            }

            return englishName;
        }
    }
}
