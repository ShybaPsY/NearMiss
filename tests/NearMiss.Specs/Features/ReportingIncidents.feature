Feature: Reporting incidents
    Any employee can report something that went wrong or nearly did.
    How serious it is decides how soon it must be investigated.

Scenario: An employee reports a near miss
    Given I am signed in as Rita Reporter
    When I report a near miss of high severity titled "Forklift nearly hit a pedestrian"
    Then the incident is reported
    And its investigation is due in 3 days
    And the history shows "Reported" by Rita Reporter

Scenario Outline: The investigation deadline follows the severity
    Given I am signed in as Rita Reporter
    When I report a near miss of <severity> severity titled "Something happened"
    Then its investigation is due in <days> days

    Examples:
        | severity | days |
        | critical | 1    |
        | high     | 3    |
        | medium   | 7    |
        | low      | 14   |

Scenario: A report needs a title
    Given I am signed in as Rita Reporter
    When I try to report a near miss of low severity titled ""
    Then I am told "Title is required."
    And nothing is saved
