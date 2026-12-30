# CLAUDE.md

## Merge every change to main right away

Every finished change goes to `main` as soon as possible. This is standing permission to merge and push to `main`: don't ask first, and don't open a pull request unless asked.

1. Commit on your working branch and push it.
2. If you changed anything the tests cover, run `dotnet test Tools/Tests`. Don't merge while something you broke is failing: fix it first.
3. Fetch `main`, merge it into your branch and sort out any conflicts, keeping both sides' work. Test again if that brought in code.
4. Merge your branch into `main` with a merge commit (`Merge <what it is> (<branch>) into the main version`) and push. If `main` has moved on in the meantime, go back to step 3. Never force-push `main`.

**Say so at the very end:** once the push to `main` has gone through, the last line of your reply says that it's merged to main. If it isn't merged, the last line says that instead, and why.
