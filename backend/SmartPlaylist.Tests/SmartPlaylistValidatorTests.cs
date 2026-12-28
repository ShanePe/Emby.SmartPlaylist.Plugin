using SmartPlaylist.Contracts;
using SmartPlaylist.Domain.Values;
using SmartPlaylist.Services.SmartPlaylist;

namespace SmartPlaylist.Tests
{
    public class SmartPlaylistValidatorTests
    {
        [Fact]
        public void ValidateCriteriaEmpty_accepts_zero_as_a_number_criterion()
        {
            var playlist = CreatePlaylistWithCriteriaValue(NumberValue.Create(0));

            Assert.True(SmartPlaylistValidator.ValidateCriteriaEmpty(playlist));
        }

        [Fact]
        public void ValidateCriteriaEmpty_rejects_an_empty_string_criterion()
        {
            var playlist = CreatePlaylistWithCriteriaValue(StringValue.Create(string.Empty));

            Assert.False(SmartPlaylistValidator.ValidateCriteriaEmpty(playlist));
        }

        private static SmartPlaylistDto CreatePlaylistWithCriteriaValue(Value value)
        {
            return new SmartPlaylistDto
            {
                RulesTree = new[]
                {
                    new RuleTreeNodeDto
                    {
                        Data = new RuleOrRuleGroupDto
                        {
                            Kind = "rule",
                            Criteria = new RuleCriteriaValueDto { Value = value }
                        }
                    }
                }
            };
        }
    }
}
