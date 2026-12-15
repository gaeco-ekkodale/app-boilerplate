# Boilerplate

A template for gaeco apps: notes on the graph.

- **App** in the menu: the notes of a use case and their links. Write a note, edit it, link it to
  another one, or ask for three sample notes.
- **Viewer** "Note" in the viewer bar: a selected note with its links, whoever wrote them.
- **Model** under `gaeco/`: the classification `Note` with the properties `title` and `text`, and the
  relation `follows`.

After the install, an admin assigns a use case to the app (Platform Config) and gives a user group the
rights on the classification `Note` in it (Access rights). Users see and edit what their groups may;
writing also needs the app's role `editor`, which the group `Admin` has. Sample notes are sent once the
use case may write notes, with the properties it may write.
