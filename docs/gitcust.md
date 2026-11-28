# Bob /gitcust catalog

Priority Agent reads customers and work items from `GET https://bob.ntsa.uk/bob/v1/gitcust`.
Override the URL with `PRIORITY_AGENT_GITCUST_URL`. The call needs no secret.

Tasks are nested on the customer. `kind` is `sc` (service call), `so` (sales order), or `wbs`.
`title` is the free-text label (the folder name when the folder has no `title.txt`).
`path` is `{customer}/{folder}`. `name` is the SimonBarnett repo name.
A customer with no subfolder has `"tasks": []`.

```json
{
  "customers": [
    {
      "name": "rees",
      "path": "rees",
      "tasks": [
        {"kind": "sc", "title": "SC263182", "path": "rees/SC263182"}
      ]
    }
  ]
}
```

The chair that is running still also returns a flat top-level `tasks` array.
Read `customers[].tasks` first. Use the flat array only when a customer has no `tasks` field.

## Adding a customer or work item

`POST`, `PUT`, and `PATCH` use the same JSON body. They add a row. They do not replace the catalog.
They do not create the git repo or the folder. The same customer name is stored once.
The same `path` plus `kind` is stored once. `title` is required and at most 240 characters.

New customer:

```json
{"customer": "acme", "path": "acme"}
```

New work item (creates the customer node when it is missing):

```json
{"customer": "acme", "task": {"kind": "sc", "title": "Boiler house heaters", "path": "acme/SC100"}}
```

Success is HTTP 202 and `{"ok": true}`. A bad body is HTTP 400.

On the chair that is running today, POST is the write that returns 202.
PUT returns 405. PATCH returns 501. PUT and PATCH are the same add in
SimonBarnett/bobiverse pull request 10390, and they apply after that build is installed.

Issues: [priority-mcp #811](https://github.com/SimonBarnett/priority-mcp/issues/811) (agent digest); bobiverse [SimonBarnett/bobiverse#9980](https://github.com/SimonBarnett/bobiverse/issues/9980) (umbrella); [SimonBarnett/bobiverse#9981](https://github.com/SimonBarnett/bobiverse/issues/9981) (webhook).
