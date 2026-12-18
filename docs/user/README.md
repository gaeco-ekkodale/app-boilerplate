# Using the Boilerplate app

The boilerplate is a template for gaeco apps; its sample app keeps notes on any node of the graph,
each with a thread of replies. How to sign in,
choose use cases and work in the shell:
[gaeco user guide](https://github.com/gaeco-ekkodale/gaeco/tree/main/docs/user).

- **Notes** in the viewer bar: select a node in any app, e.g. a building in the Instances, and open the
  tab **Notes**. It shows the threads on the node and a field to write a new note on it. Nodes with
  notes are marked where an app shows such marks. A note created as a node in another app, e.g. with
  Create in the Instances, starts empty: the tab asks for its title and text, and whoever saves them
  first is its author.
- **Boilerplate** in the menu: the overview of all threads of a use case, the last active first, with a
  search. Open a thread to read it and reply; clicking its node selects the node and opens the viewer
  bar. Each note shows who wrote it and when.
- **Edit** (pencil) changes a note or your own reply right where it is shown; **Delete** (bin) removes a
  note for everyone with its whole thread, also one created in the Instances or a sample, or your own
  reply. **Ctrl+Enter** sends or saves, **Esc** cancels. Other apps show a note as one node; its
  replies appear in the tab **Notes** of the viewer bar.
- **Add samples** (the sparkle icon in the header) asks for two sample notes on a node of the use case,
  one with a name you may read: they are sent once the use case may write notes,
  with the properties it may write, and again when that changes; **Remove samples** withdraws them.

Before that, an admin assigns a use case to the app (Platform Config) and gives a user group the
rights on the classification `Note` in it (Access rights). You see and edit only what your groups may;
writing also needs the app's role `editor`, which the group `Admin` has.
