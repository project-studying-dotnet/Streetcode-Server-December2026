# Streetcode Server: Product Requirements Document

**Status:** draft for PM and BA review.

This draft was reverse-engineered from the code, the README and the DevOps
reports in `REPORTS/`. It describes what the backend does today, not an agreed
scope. Where the sources say nothing, the point is listed under
[Open questions](#open-questions). The requirements document kept by the BA
takes precedence over this draft.

## 1. Vision and mission

- **Vision:** the largest platform about the history of Ukraine, built in the
  space of cities.
- **Mission:** to fill the gaps in the historical memory of Ukrainians.

## 2. Scope

This document covers the server: the HTTP API, its data and background jobs.
The web client lives in `Streetcode-Client-December2026`.

## 3. Users

| Actor | Needs | Support in the API today |
|---|---|---|
| Visitor | Browse and read streetcodes and related material | Read endpoints |
| Visitor | Send feedback, make a donation | Email and payment endpoints |
| Content manager or administrator | Create and maintain content | Partial, see 4.3 |

The data model has the roles `MainAdministrator`, `Administrator` and
`Moderator`. No sign-in or role check is implemented in the API.

## 4. Functional requirements (as implemented)

### 4.1 Streetcodes

A streetcode is a page about a person or an event. It has a status (`Draft`,
`Published`, `Deleted`), an index number and a transliterated URL.

The API returns:

- a streetcode by id or by URL, and short forms of it;
- lists for the main page and the catalog, filtering and a total count.

### 4.2 Content attached to a streetcode

| Area | Content |
|---|---|
| Text | main text, facts, terms and related terms |
| Media | images, audio, video, art gallery, subtitles |
| Context | tags, timeline items, historical contexts, related figures |
| Geography | coordinates, toponyms |
| Sources and support | source categories, partners, donation links |
| Team | team members, positions, links |

Toponyms come from the Ukrposhta address file, imported by a background job.

### 4.3 Content management

Only these entities can be changed through the API:

| Entity | Operations |
|---|---|
| Partners | create, update, delete |
| Related terms | create, update, delete |
| Images, audio | create, delete |
| Related figures | create, delete |
| Team positions, team member links | create |

There are no endpoints to create or update a streetcode. News has
application-layer handlers but no controller.

### 4.4 Integrations

| Integration | Purpose | Without its secret |
|---|---|---|
| monobank | create a donation invoice | payments are off |
| Instagram | show the feed | feed is off |
| SMTP | send feedback by email | email is off |
| Ukrposhta | address data for toponyms | job runs outside `Local` only |

### 4.5 Background jobs

Outside the `Local` environment, monthly jobs import the address file and
delete stored files that no database record refers to.

## 5. Non-functional requirements

| Area | Current state |
|---|---|
| Platform | .NET 6, MS SQL Server |
| Availability (staging) | two or more instances behind a load balancer, rolling deploys |
| Stored files | encrypted with AES before they are written |
| Configuration | secrets only in environment variables |
| Quality | SonarQube Quality Gate, 80% coverage on new code |
| Security checks | gitleaks on every pull request, Trivy on images in Jenkins |
| Performance, accessibility, backup targets | not defined |

## 6. Known gaps

- Authentication and authorization are not implemented. The team staging is
  protected by GitHub sign-in in front of the application.
- .NET 6 is out of support; the upgrade is tracked in the repository issues.
- The API only applies migrations at start, so a new database has no content.

## Open questions

1. Who are the target users, and which user journeys must the first release
   cover?
2. Is an admin panel with sign-in in scope, and what may each of the three
   roles do?
3. How is streetcode content created, given that the API has no endpoints to
   create or update a streetcode?
4. Is News part of the product?
5. Are donations in scope, and must a payment result be tracked after the
   invoice is created?
6. What are the targets for availability, response time, traffic and backups?
7. Which success metrics matter, and is view or QR code statistics
   (`StatisticRecord`) required?
