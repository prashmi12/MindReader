# 📚 MindReader

### AI-Powered Personal Reading Intelligence Platform

---

## 🧠 About The Project

**MindReader** is an AI-powered reading intelligence system that transforms your personal book collection into a searchable, structured, and intelligent knowledge base.

Instead of simply storing books, this platform allows users to:

* Upload PDF or EPUB books
* Extract and structure book content
* Perform semantic search across books
* Ask AI-powered contextual questions
* Analyze reading patterns and trends

It acts as a personal knowledge engine built on modern cloud and AI technologies.

---

## 🌍 Project Vision

Modern readers consume vast amounts of knowledge but struggle to:

* Recall insights from past readings
* Connect themes across books
* Structure and reuse intellectual learning

**The vision of MindReader** is to:

> Transform passive reading into an intelligent, searchable, and evolving knowledge system.

This project bridges literature and artificial intelligence to create a personal “MindReder”

---

## 🛠 Technology Stack

### Backend

* .NET 8 Web API
* Entity Framework Core
* Clean Architecture principles
* Background Hosted Services

### Frontend

* React (TypeScript)
* Axios
* Recharts (for analytics dashboard)

### Database

* SQL Server (Metadata & structured data)
* Azure AI Search (Vector Indexing)

### Storage

* Azure Blob Storage (Book files)

### AI & NLP

* Azure OpenAI (Embeddings + GPT models)
* Semantic Search
* Retrieval Augmented Generation (RAG)

---

## ✨ Key Features

* 📂 Upload PDF / EPUB books
* 🗄 Store structured metadata in SQL Server
* 🧩 Automatic text extraction & chunking
* 🔎 Semantic search across book content
* 🤖 AI-powered contextual Q&A
* 📊 Reading analytics dashboard
* 📚 Cross-book theme comparison
* 🔐 Secure and scalable architecture

---

## ⚙️ Technical Logic

The system follows a structured pipeline:

### Phase 1: Upload & Storage

User uploads book → File stored in Blob Storage → Metadata saved in SQL

### Phase 2: Text Processing

Text extracted from PDF/EPUB → Cleaned → Chunked → Stored in database

### Phase 3: Embeddings & Indexing

Each chunk converted into embedding vector → Stored in vector index

### Phase 4: RAG Query Flow

User asks question → Query embedding generated → Top matching chunks retrieved → GPT generates contextual answer using retrieved data

### High-Level Architecture

```
User → React UI → .NET API → SQL Server
                            → Blob Storage
                            → Azure OpenAI
                            → Vector Search
```

This ensures:

* Scalability
* Context grounding
* Reduced hallucination
* Efficient retrieval

---

## 🚀 Prerequisites & Installation

### Prerequisites

* .NET 8 SDK
* Node.js (v18+ recommended)
* SQL Server (LocalDB or Azure SQL)
* Azure Subscription (for OpenAI & Blob Storage)
* Visual Studio / VS Code

---

### Backend Setup

1. Clone repository

```
git clone <repo-url>
```

2. Update `appsettings.json`

```
{
  "ConnectionStrings": {
    "DefaultConnection": "Your SQL Server Connection String"
  },
  "AzureOpenAI": {
    "Endpoint": "Your Endpoint",
    "ApiKey": "Your Key"
  }
}
```

3. Apply migrations

```
dotnet ef database update
```

4. Run project

```
dotnet run
```

---

### Frontend Setup

```
cd client
npm install
npm start
```

---

## 📖 Usage Example

### Upload Book

* Navigate to Upload Page
* Select PDF or EPUB file
* Submit
* Book appears in dashboard

### Ask Question

Example query:

```
How does this book describe grief?
```

System will:

* Retrieve relevant chunks
* Generate contextual AI response
* Cite source book

---

## 📦 Libraries Used

### Backend

* Microsoft.EntityFrameworkCore
* Azure.AI.OpenAI
* Azure.Storage.Blobs
* PdfPig (PDF extraction)
* EPUBSharp (EPUB parsing)

### Frontend

* React
* Axios
* Recharts

---

## 💡 Inspiration & References

This project is inspired by:

* The concept of “MindReader” knowledge systems
* Retrieval Augmented Generation (RAG) architecture
* Modern AI-powered productivity tools
* Semantic search and vector databases
* Cloud-native scalable architecture design

Technical references include:

* Azure OpenAI documentation
* Vector search architecture patterns
* Clean architecture design principles

---

## 👩‍💻 Author

**Preity Rashmi**
AI & Cloud Engineer | NLP Enthusiast | Avid Reader

With a passion for literature and artificial intelligence, this project represents the intersection of storytelling, structured knowledge, and modern AI systems.

---

## 🙌 Credits

Special thanks to:

* The open-source community
* Azure AI documentation
* Research in Retrieval Augmented Generation systems
* The literary works that inspired the creation of this platform

