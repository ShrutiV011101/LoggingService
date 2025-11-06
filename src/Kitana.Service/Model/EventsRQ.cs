using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Service.Model
{
    public class EventsRQ
    {
        [Required(ErrorMessage = "The ActionTitle field is required.")]
        public string ActionTitle { get; set; }

        [Required(ErrorMessage = "The TargetType field is required."), MinLength(1)]
        [ExactlyThreeItems(ErrorMessage = "only three TargetTypes allowed")]
        public List<string> TargetType { get; set; }

        [Required(ErrorMessage = "The EventCode field is required.")]
        public string EventCode { get; set; }
    }

    public class EventsUpdateRQ
    {
        public string ActionTitle { get; set; }
        [AllowNull]
        [ExactlyThreeItems(ErrorMessage = "only three TargetTypes allowed")]
        public List<string> TargetType { get; set; }
    }



    public class ExactlyThreeItemsAttribute : ValidationAttribute
    {
        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            var targetTypes = value as List<string>;
            if(targetTypes == null)
            {
                return ValidationResult.Success;
            }
            if (targetTypes.Count > 3)
            {
                return new ValidationResult(ErrorMessage);
            }

            return ValidationResult.Success;
        }
    }

}


