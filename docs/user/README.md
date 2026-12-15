# Using the Boilerplate app

The boilerplate is a template for gaeco apps; its sample app keeps notes on the graph. How to sign in,
choose use cases and work in the shell:
[gaeco user guide](https://github.com/gaeco-ekkodale/gaeco/tree/main/docs/user).

- **Boilerplate** in the menu: pick the use case, then see its notes and their links. **New note**
  writes one note as you; edit it, link it to another note (`follows`) or withdraw it. **Add samples**
  asks for the app's sample notes: they are sent once the use case may write notes, with the
  properties it may write, and again when that changes; **Remove samples** withdraws them.
- **Note** in the viewer bar: click a note, and the viewer bar shows it with its links in both
  directions, whoever wrote them. Clicking a link selects the other note.

Before that, an admin assigns a use case to the app (Platform Config) and gives a user group the
rights on the classification `Note` in it (Access rights). You see and edit only what your groups may;
writing also needs the app's role `editor`, which the group `Admin` has.
