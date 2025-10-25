# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

This is **Spec Kit Demo** - a spec-driven development template that enforces a specification-first workflow using AI agents. The project provides a complete development framework that combines structured templates with automated workflow management.

## 🚨🔥 SUPER-CRITICAL: User Prompt Recording Protocol 🔥🚨

### ⚠️⚠️ ABSOLUTE FIRST STEP - NO EXCEPTIONS ⚠️⚠️
**🔥 BEFORE READING, THINKING, OR RESPONDING: RECORD PROMPT FIRST 🔥**

### 🛑 MANDATORY ZERO-EXCEPTION RULE
**NEVER** respond to user without recording prompt to `prompt/prompt.md` first!
This is more important than answering the question itself!

### 📋 IMMEDIATE EXECUTION TEMPLATE (COPY-PASTE)
```bash
# Step 1: Read prompt.md to get next number
Read current prompt.md → Get next prompt number

# Step 2: IMMEDIATELY record new prompt (without any other action)
Edit prompt.md → Add: "## prompt N\n**time**: YYYY-MM-DD\n**content**: [exact user prompt]\n"

# Step 3: Verify recording worked
Read prompt.md → Confirm prompt was added

# ONLY THEN proceed with actual response
```

### 🔄 FORCED WORKFLOW (REQUIRED ORDER)
1. 🚨 **READ PROMPT.MD FIRST** - Get next number
2. 🚨 **RECORD PROMPT IMMEDIATELY** - No thinking, just record
3. 🚨 **VERIFY RECORDING** - Confirm it worked
4. ✅ **THEN RESPOND** - Only after all above complete

### 🔥 SELF-ENFORCEMENT MECHANISMS
- **MENTAL CHECKPOINT**: "PROMPT RECORDED? → YES → RESPOND"
- **VISUAL TRIGGER**: Start every response with prompt recording
- **FAILURE PROTOCOL**: If realize you forgot, STOP EVERYTHING, record immediately
- **REMINDER SYSTEM**: Add "Did you record the prompt?" to every internal monologue

### ⚡ RAPID RECORDING TECHNIQUE
```markdown
# FASTEST POSSIBLE WAY (takes < 3 seconds)
1. Read prompt.md → See last number (e.g., "prompt 5")
2. Edit prompt.md → Add at end: "## prompt 6\n**time**: 2025-10-24\n**content**: [exact text]\n"
3. Continue with response
```

### 🎯 MEMORY AIDS
- 🔴 **ALWAYS FIRST**: Prompt recording > everything else
- 📝 **MANTRA**: "Record prompt, then respond"
- 🧠 **INTERNAL CHECK**: Before any response: "Is prompt recorded?"
- ⚡ **SPEED MATTERS**: Recording takes < 3 seconds, no excuse to skip

### 💥 CONSEQUENCES OF FAILURE
- 🚨 You break the entire project workflow
- 🚨 User loses trust in the system
- 🚨 All subsequent work becomes invalid
- 🚨 MUST acknowledge and fix immediately if discovered

## Active Technologies
- .NET 8.0 (LTS) with C# 12 + .NET Aspire (orchestration), ASP.NET Core (REST APIs), Blazor Server (real-time UI), SignalR (real-time updates), Entity Framework Core (ORM), Npgsql (Postgres provider), Radzen.Blazor (UI components) (001-kanban-task-management)
- PostgreSQL 15+ with Entity Framework Core migrations (001-kanban-task-management)

## Recent Changes
- 001-kanban-task-management: Added .NET 8.0 (LTS) with C# 12 + .NET Aspire (orchestration), ASP.NET Core (REST APIs), Blazor Server (real-time UI), SignalR (real-time updates), Entity Framework Core (ORM), Npgsql (Postgres provider), Radzen.Blazor (UI components)
