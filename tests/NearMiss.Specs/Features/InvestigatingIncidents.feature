Feature: Investigating incidents
    Supervisors investigate reported incidents: they name an investigator,
    find the root cause and plan corrective actions.

Background:
    Given Rita Reporter reported an incident of medium severity

Scenario: A supervisor starts the investigation
    Given I am signed in as Sam Supervisor
    When I start the investigation with Sofia Supervisor as investigator
    Then the incident is under investigation
    And the history shows "Investigation started" by Sam Supervisor

Scenario: Reporters cannot run investigations
    Given I am signed in as Walter Worker
    When I try to start the investigation with Sam Supervisor as investigator
    Then I am told I am not allowed to do that

Scenario: Only supervisors and admins can investigate
    Given I am signed in as Sam Supervisor
    When I try to start the investigation with Walter Worker as investigator
    Then I am told "The investigator must be a supervisor or an admin."

Scenario: An investigation without a root cause becomes overdue
    Given the investigation was started by Sam Supervisor
    When 8 days pass
    Then the investigation is overdue

Scenario: Recording the root cause settles the deadline
    Given the investigation was started by Sam Supervisor
    And I am signed in as Sam Supervisor
    When I record the root cause "Blind corner without a mirror"
    And 8 days pass
    Then the investigation is not overdue
