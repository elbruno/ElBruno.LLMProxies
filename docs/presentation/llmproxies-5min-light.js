(function () {
  const slides = Array.from(document.querySelectorAll(".slide"));
  const prevBtn = document.getElementById("prevBtn");
  const nextBtn = document.getElementById("nextBtn");
  const counter = document.getElementById("counter");
  const progressBar = document.getElementById("progressBar");
  const notesPanel = document.getElementById("notesPanel");

  let current = 0;
  let notesVisible = false;

  function clamp(index) {
    if (index < 0) {
      return 0;
    }
    if (index >= slides.length) {
      return slides.length - 1;
    }
    return index;
  }

  function renderNotes() {
    if (!notesVisible) {
      notesPanel.classList.remove("show");
      return;
    }

    const notes = slides[current].dataset.notes || "No presenter notes for this slide.";
    notesPanel.textContent = notes;
    notesPanel.classList.add("show");
  }

  function render() {
    slides.forEach((slide, idx) => {
      slide.classList.toggle("active", idx === current);
      slide.setAttribute("aria-hidden", idx === current ? "false" : "true");
    });

    prevBtn.disabled = current === 0;
    nextBtn.disabled = current === slides.length - 1;
    counter.textContent = `${current + 1} / ${slides.length}`;
    progressBar.style.width = `${((current + 1) / slides.length) * 100}%`;
    renderNotes();
  }

  function goTo(index) {
    current = clamp(index);
    render();
  }

  function next() {
    goTo(current + 1);
  }

  function prev() {
    goTo(current - 1);
  }

  function toggleNotes() {
    notesVisible = !notesVisible;
    renderNotes();
  }

  function toggleFullscreen() {
    if (!document.fullscreenElement) {
      document.documentElement.requestFullscreen?.();
    } else {
      document.exitFullscreen?.();
    }
  }

  prevBtn.addEventListener("click", prev);
  nextBtn.addEventListener("click", next);

  document.getElementById("deck").addEventListener("click", () => {
    if (current < slides.length - 1) {
      next();
    }
  });

  document.addEventListener("keydown", (event) => {
    if (event.key === "ArrowRight" || event.key === "PageDown" || event.key === " ") {
      event.preventDefault();
      next();
      return;
    }

    if (event.key === "ArrowLeft" || event.key === "PageUp") {
      event.preventDefault();
      prev();
      return;
    }

    if (event.key === "Home") {
      event.preventDefault();
      goTo(0);
      return;
    }

    if (event.key === "End") {
      event.preventDefault();
      goTo(slides.length - 1);
      return;
    }

    if (event.key === "n" || event.key === "N") {
      event.preventDefault();
      toggleNotes();
      return;
    }

    if (event.key === "f" || event.key === "F") {
      event.preventDefault();
      toggleFullscreen();
    }
  });

  render();
})();
