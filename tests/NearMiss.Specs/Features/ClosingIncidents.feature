Feature: Closing incidents
    An incident is closed only when the investigation is complete:
    the root cause is known and every corrective action is finished.

Background:
    Given Rita Reporter reported an incident of high severity
    And the investigation was started by Sam Supervisor
    And the root cause "Blind corner without a mirror" was recorded
    And Sam Supervisor asked Walter Worker to "Install a convex mirror" within 5 days

Scenario: An open action keeps the incident open
    Given I am signed in as Sam Supervisor
    When I try to close the incident with "Mirror installed"
    Then I am told "1 corrective action is still open."
    And the incident is under investigation

Scenario: The assignee finishes the work and the supervisor closes
    Given I am signed in as Walter Worker
    And I complete the action with "Mirror installed, photo attached"
    And I am signed in as Sam Supervisor
    When I close the incident with "Mirror installed; drivers briefed"
    Then the incident is closed
    And the history shows "Closed" by Sam Supervisor

Scenario: A serious incident needs at least one completed action
    Given I am signed in as Sam Supervisor
    And I cancel the action because "Wrong place"
    When I try to close the incident with "Nothing to do"
    Then I am told "High and critical incidents need at least one completed corrective action."

Scenario: Only the assignee or a manager completes an action
    Given I am signed in as Rita Reporter
    When I try to complete the action with "Done"
    Then I am told I am not allowed to do that

Scenario: An overdue action is flagged
    When 6 days pass
    Then the action is overdue

Scenario: A closed incident can be reopened
    Given I am signed in as Walter Worker
    And I complete the action with "Mirror installed"
    And I am signed in as Sam Supervisor
    And I close the incident with "Mirror installed"
    When I reopen the incident because "It happened again on the night shift"
    Then the incident is under investigation
    And the history shows "Reopened" by Sam Supervisor
