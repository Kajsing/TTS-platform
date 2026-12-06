# Reader story collections

Proposed 2026-12-06. This is a plan for the local Windows Reader. Implementation
and conversion of existing library entries are separate milestones.

A story appears once in the library. It has one ordered chapter list, one
listening position and one queue entry. Reader advances into the next chapter
across internal part boundaries. A later import of the same story adds chapters
to that entry. Part numbers and size limits belong in import diagnostics. The
normal import summary shows the story, chapter range and any issues.

The pilot covers *Star Wars: Rise of the Battlemage* (eight existing entries,
through chapter 367) and *Headquarters: Capital Wasteland* (three existing
entries, through chapter 80). These are the verified ranges from the Dec 6
import. Recheck the live library when the pilot is prepared.

## Design

- Add a stable collection ID, a display title, a folder and an ordered
  membership relation to existing Reader documents. Reuse those documents as
  storage parts and keep their stable document, block and chapter IDs.
  Standalone articles continue to use their existing contracts.
- Use a verified source story key within the folder for managed web imports.
  Display titles remain editable. For structured files, use an explicit
  destination when adding chapters to an existing story. Use the existing
  heading-level selection to find chapter boundaries.
- Reuse the [part policy](reader_desktop_import_parts.md) with a 900,000 ceiling
  for both normalized code points and UTF-16 units. Count separators and
  stored headings, and retain the independent block, write and metadata
  bounds. Partition at whole chapters. An oversized chapter requires an
  actionable import error. A continuation can start a fresh internal part even
  when the current part has capacity. Packing it into that part can be measured
  separately if the number of internal documents becomes a concern.
- Give each chapter a stable address backed by its part and existing source
  anchor. Use a collection revision for membership/order and part content
  revisions for text and anchors. Page the chapter catalog and load only the
  destination text page. Reuse [paged chapter navigation](reader_paged_chapters.md)
  and its revision and cancellation checks. Keep chapter order stable on append.
- Keep collection creation, membership and import grants within the existing
  folder boundary. Resolve every member under the current privacy authorization
  and recheck before returning data or committing. Keep collection-wide move,
  restore and Trash operations atomic before exposing them. Expose grouped
  playback and chapter navigation first. Retain the existing per-document
  editor through an explicit chapter action once its limits and undo semantics
  have been verified.

## Implementation order

1. **One library entry and chapter list.** Implement additive collection
   metadata and local read contracts. Show one row per collection, with a
   chapter count and a single chapter selector. Browse, search and paginate
   library results at the story level. Resolve results to the matching chapter
   while keeping each request and cached text page bounded. Preserve standalone
   library behavior and folder visibility. Validate on a synthetic story that
   exceeds the continuous editor cap.
2. **Continuous playback and resume.** Put one story in the queue and hand off
   playback to the next part on normal completion, independently of queue
   auto-advance. The queue item completes at the end of the story. Reuse source
   maps, a single active stream and the playback request budget. Save the last
   audible source cursor as part ID plus block ID and offset. Pause, Stop, a
   competing navigation or a failed handoff must preserve the correct cursor
   and prevent late audio from starting. Bookmarks resolve to the original
   source anchors across part boundaries. Repeat spoken import intros only when
   they belong to the story; skip known duplicate import wrappers after the
   first part using verified provenance and source spans. Preserve uncertain
   prefixes until reviewed.
3. **Import into the same story.** Connect the managed MCP path first, then the
   structured desktop import preview. Use existing stable delivery identities
   and receipts. Check the source key, chapter sequence, membership and folder
   within the write transaction. Publish a part with its first committed chapter
   and advance the collection revision with each visible delivery. If a batch
   stops, keep committed chapters accessible and resume with the original keys
   and payload. The library still shows one story. Test replay after a lost
   response, concurrent deliveries, an active playback lease and later imports
   while a story is open.
4. **Group existing stories.** Preview the proposed order and chapter ranges.
   Use managed assignments and chapter receipts as candidates, then compare
   them with current text and chapter markers. Legacy parts can use verified
   provenance or an explicitly reviewed mapping. Pause a conversion with
   conflicting order, gaps, ambiguous positions, or inconsistent folder
   ownership for review. Attach existing document IDs in one transaction
   without copying prose. Preserve per-part positions and bookmarks as recovery
   data. Show the proposed resume point and existing queue associations in the
   preview. Keep current queue order and require a choice where multiple part
   items would map ambiguously to one story item. Provide an ungroup operation
   that restores the prior library presentation and retains newly imported
   chapters. Rehearse on isolated data before enabling the pilot in the live
   library.

## Release checks

- Use a synthetic eight-part story and a standalone control. Opening the story,
  searching the library and jumping between the first and last chapters must
  keep source reads and client memory bounded. Verify clean paragraph joins,
  exact chapter text and stable bookmarks, including Unicode offsets and an
  internal part just below the cap.
- Exercise both ends of a part in the compiled Windows Reader and real local
  service. Record source spans to prove each paragraph is spoken once across the
  handoff, with the selected voice/rate and correct highlighting. Verify Pause
  and restart at the boundary, cancellation during a delayed handoff, and
  independent background traffic while playback continues.
- Import new chapters twice with the same keys and verify one library entry,
  exact chapter order, no duplicate text, and unchanged resume/bookmark targets.
  Cover privacy lock/move races, missing or stale parts, and rollback of a
  failed grouping. Rehearse grouping and ungrouping with existing bookmarks and
  queue items. Check scoped service and client tests, lint, shared contracts and
  Windows smoke before pilot activation.

The validated path should reuse the existing source and playback infrastructure.
The first benchmark should measure reads and boundary latency before introducing
prefetch or changing the storage limits.
